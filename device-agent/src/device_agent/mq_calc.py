"""Rs/R0 sensor math shared by the MQ-7 (CO) and MQ-135 (general air-quality) channels.

The sensors are resistive gas sensors wired as a voltage divider: Vout is measured
across a fixed load resistor RL in series with the sensor. Gas concentration is
estimated from the ratio of the sensor's resistance in the current air (Rs) to its
resistance in clean, calibration-reference air (R0), using a power-law curve fit
to each sensor's published datasheet sensitivity graph.

IMPORTANT: the curve-fit coefficients below are the widely-published approximations
of each datasheet's log-log Rs/R0-vs-ppm graph, not a laboratory calibration against
a reference gas analyzer. co_ppm should be treated as an estimate, and
air_quality_index_raw (from the MQ-135) is a general uncalibrated air-quality proxy,
not a certified CO2 measurement. See docs/calibration.md for full limitations.
"""

from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True)
class MqCurveFit:
    """Power-law approximation: ppm = a * (rs_ro_ratio) ** b."""

    a: float
    b: float

    def ppm(self, rs_ro_ratio: float) -> float:
        if rs_ro_ratio <= 0:
            raise ValueError("rs_ro_ratio must be > 0")
        return self.a * (rs_ro_ratio**self.b)


# Curve-fit coefficients derived from the MQ-7 and MQ-135 datasheet sensitivity
# curves (Rs/R0 vs. ppm, log-log axes). See docs/calibration.md for the source
# curves and the fitting method.
MQ7_CO_CURVE = MqCurveFit(a=99.042, b=-1.518)
MQ135_AIR_QUALITY_CURVE = MqCurveFit(a=110.47, b=-2.862)


def compute_rs(v_out: float, v_supply: float, r_load_ohms: float) -> float:
    """Sensor resistance from the voltage-divider circuit: Rs = (Vc - Vout)/Vout * RL."""
    if v_out <= 0:
        raise ValueError("v_out must be > 0 (division by zero in the Rs formula)")
    if v_out >= v_supply:
        raise ValueError("v_out must be strictly less than v_supply")
    return (v_supply - v_out) / v_out * r_load_ohms


def rs_ro_ratio(rs_ohms: float, r0_ohms: float) -> float:
    if r0_ohms <= 0:
        raise ValueError(
            "r0_ohms must be > 0 -- has the sensor been calibrated in clean air? "
            "See docs/calibration.md"
        )
    return rs_ohms / r0_ohms
