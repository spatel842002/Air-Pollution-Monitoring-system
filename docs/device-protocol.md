# Device protocol

## Message contract

The device (real or simulated) and every downstream consumer agree on three
JSON Schema documents in `contracts/schemas/`:

- `telemetry.schema.json` -- a single sensor reading
- `command.schema.json` -- start/stop/set_publish_interval sent to a device
- `alert.schema.json` -- an alert raised by `processing-api`

`device-agent` validates every outgoing telemetry message and every incoming
command against these schemas before acting on them (see
`device_agent/schemas.py` and `device_agent/agent.py`). `ingestion-service`
re-validates telemetry independently on the receiving side -- the device is
not trusted to have validated correctly, and a device running old/buggy
firmware that emits a malformed message is rejected (and counted, see
`TelemetryBridge.rejected_count`) rather than silently corrupting downstream
state.

## Simulator vs. hardware: literally the same code path

`device-agent`'s `DeviceAgent` class (`device_agent/agent.py`) has no
knowledge of whether it's reading a real ADS1115 over I2C or the
`SimulatedVoltageSource`. Both implement the same `VoltageSource.read_volts(channel)`
interface (`device_agent/sensors/base.py`); `cli.py` picks which one to
construct based on `--mode hardware` vs `--mode simulate`, then hands it to
the identical `DeviceAgent`. That means:

- The Rs/R0 math, the telemetry message shape, the command handling, and the
  MQTT topics are identical in both modes.
- "The simulator uses the same telemetry contract as hardware" is a structural
  fact, not a claim -- there is no second code path that could drift from the
  first.

## Startup and command lifecycle

1. `device-agent --mode simulate` (or `--mode hardware`) loads config from
   environment variables (`device_agent/config.py`), failing fast with a
   clear message if `DEVICE_ID` is missing.
2. Connects to the MQTT broker, subscribes to `devices/{device_id}/commands`.
3. Publishes a telemetry reading every `PUBLISH_INTERVAL_SECONDS` (default 5s)
   on `devices/{device_id}/telemetry`, unless paused by a `stop` command.
4. Reacts to `start`, `stop`, and `set_publish_interval` commands. Commands
   are deduplicated by `command_id` against the single most-recently-applied
   command (protects against an MQTT QoS 1 redelivery of the same message;
   see [docs/mqtt-topics.md](mqtt-topics.md) for why that's sufficient here).

## Sensor reading pipeline (real hardware)

```
ADS1115 (I2C, 16-bit ADC)
  -> raw voltage per channel (channel 0 = MQ-7/CO, channel 1 = MQ-135/air quality)
  -> Rs = (Vsupply - Vout) / Vout * Rload   (mq_calc.compute_rs)
  -> Rs/R0 ratio                             (mq_calc.rs_ro_ratio, R0 from calibration)
  -> ppm estimate via datasheet curve fit    (mq_calc.MQ7_CO_CURVE / MQ135_AIR_QUALITY_CURVE)
```

See [docs/calibration.md](calibration.md) for what these numbers do and do
not mean, and [docs/hardware-bom.md](hardware-bom.md) for the physical wiring.
