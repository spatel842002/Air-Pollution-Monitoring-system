# Sensor calibration and limitations

This document exists because it is easy to overstate what an MQ-7/MQ-135 +
ADS1115 rig actually measures. Read it before trusting -- or presenting --
any number this system produces.

## What is actually being measured

Both sensors are resistive gas sensors: a heated metal-oxide element whose
resistance changes in the presence of target gases. The circuit is a simple
voltage divider (sensor in series with a fixed load resistor `R_load`), and
`device_agent/mq_calc.py` implements:

1. `Rs = (V_supply - V_out) / V_out * R_load` -- the sensor's resistance right
   now, from the divider voltage.
2. `rs_ro_ratio = Rs / R0` -- the ratio to the sensor's resistance in known
   clean air (`R0`), which must be established per-sensor during calibration
   (see below).
3. `ppm = a * (rs_ro_ratio) ** b` -- a power-law curve fit to the sensor
   datasheet's published log-log sensitivity graph.

## Why `co_ppm` is an estimate, not a certified measurement

The `a`/`b` coefficients in `MQ7_CO_CURVE` are read off the manufacturer's
published Rs/R0-vs-ppm sensitivity graph, not fit against a reference gas
analyzer in a lab. MQ-7 sensors also have known cross-sensitivity to other
combustible gases and a real temperature/humidity dependence that this
implementation does not compensate for. Treat `co_ppm` as an order-of-magnitude
estimate suitable for relative trend-watching and demo alerting, not as a
certified CO measurement.

## Why `air_quality_index_raw` is explicitly NOT calibrated CO2

The MQ-135 is a general air-quality sensor sensitive to a broad mix of gases
(CO2, ammonia, benzene, smoke, and more) with no single-gas selectivity. It
requires real per-gas calibration against known reference concentrations to
report any specific gas's ppm defensibly -- this project does not have that
calibration data. `air_quality_index_raw` is therefore left as exactly what
it is: an uncalibrated, unitless relative index from `MQ135_AIR_QUALITY_CURVE`.
**Nowhere in this codebase or its documentation should this value be
presented as a CO2 ppm reading.** If you see it labeled that way, it's a bug --
please report it.

## `R0`: why it's a required, non-defaulted-to-zero config value

`R0` (sensor resistance in clean, calibration-reference air) varies between
individual sensor units and drifts with age. `SENSOR_R0_CO_OHMS` and
`SENSOR_R0_AIR_QUALITY_OHMS` default to `10000` in `.env.example` purely so
the simulator has *something* plausible to divide by -- that default is not a
calibration and should never be used with real hardware. To calibrate a real
sensor:

1. Power the sensor in genuinely clean outdoor air (or a certified
   zero-gas reference) for its datasheet-specified burn-in/warm-up period
   (MQ-7/MQ-135: typically 24-48 hours for a stable baseline).
2. Read the steady-state `Rs` (via the same voltage-divider formula above).
3. Set `SENSOR_R0_CO_OHMS`/`SENSOR_R0_AIR_QUALITY_OHMS` to that `Rs` value.

## Environmental factors not compensated for

Temperature and humidity both shift Rs/R0 curves; `TelemetryReadings` has
`temperature_celsius`/`humidity_percent` fields reserved for a future
temperature/humidity sensor, but no compensation is currently applied even
when those fields are populated.

## Bottom line

This project is an educational/portfolio demonstration of an MQTT-to-cloud
telemetry pipeline built around hobbyist-grade gas sensors. It is not a
certified air-quality monitoring instrument and must not be used for safety,
regulatory, or medical decisions.
