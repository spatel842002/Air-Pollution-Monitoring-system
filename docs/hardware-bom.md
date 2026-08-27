# Hardware bill of materials

For running `device-agent --mode hardware` on real hardware. None of this is
required to run the project -- `--mode simulate` needs no hardware at all.

| Component | Purpose | Notes |
|---|---|---|
| Raspberry Pi (any model with I2C, e.g. Pi 3B+/4/5) | Runs `device-agent` | Needs I2C enabled (`raspi-config` -> Interface Options -> I2C) |
| Adafruit ADS1115 16-bit ADC breakout | Reads analog sensor voltages over I2C | Default I2C address `0x48`; wired via `device_agent/sensors/ads1115.py` |
| MQ-7 gas sensor module | Carbon monoxide (CO) sensing | Needs its own heater supply per datasheet duty cycle; connect its analog output through a voltage divider into ADS1115 channel 0 |
| MQ-135 gas sensor module | General air-quality sensing | Same wiring pattern, ADS1115 channel 1 |
| Fixed load resistor (`R_load`, matches `SENSOR_R_LOAD_OHMS`) | Completes the voltage-divider circuit for each sensor | Typically ~10k ohm per datasheet reference circuit; verify against your specific module's onboard circuitry -- some breakout boards already include this resistor |
| Breadboard + jumper wires | Prototyping | |
| 5V power supply capable of driving both sensor heaters + the Pi | Power | Undersized supplies cause voltage sag that corrupts Rs readings |

## Wiring summary

```
MQ-7  analog out --[voltage divider]--> ADS1115 A0 --I2C--> Raspberry Pi
MQ-135 analog out --[voltage divider]--> ADS1115 A1 --I2C--> Raspberry Pi
```

## Before trusting any reading from real hardware

1. Follow the sensor's datasheet burn-in period (24-48h is typical for
   MQ-7/MQ-135) before calibrating.
2. Calibrate `SENSOR_R0_CO_OHMS`/`SENSOR_R0_AIR_QUALITY_OHMS` per
   [docs/calibration.md](calibration.md) -- the `.env.example` defaults are
   placeholders for the simulator only.
3. Re-read [docs/calibration.md](calibration.md)'s limitations section,
   especially regarding `air_quality_index_raw` not being CO2 ppm.
