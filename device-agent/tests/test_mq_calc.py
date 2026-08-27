import pytest

from device_agent import mq_calc


def test_compute_rs_matches_voltage_divider_formula() -> None:
    rs = mq_calc.compute_rs(v_out=2.5, v_supply=5.0, r_load_ohms=10_000)
    assert rs == pytest.approx((5.0 - 2.5) / 2.5 * 10_000)


def test_compute_rs_rejects_zero_voltage() -> None:
    with pytest.raises(ValueError):
        mq_calc.compute_rs(v_out=0.0, v_supply=5.0, r_load_ohms=10_000)


def test_compute_rs_rejects_v_out_at_or_above_supply() -> None:
    with pytest.raises(ValueError):
        mq_calc.compute_rs(v_out=5.0, v_supply=5.0, r_load_ohms=10_000)


def test_rs_ro_ratio() -> None:
    assert mq_calc.rs_ro_ratio(rs_ohms=20_000, r0_ohms=10_000) == pytest.approx(2.0)


def test_rs_ro_ratio_rejects_zero_r0() -> None:
    with pytest.raises(ValueError):
        mq_calc.rs_ro_ratio(rs_ohms=20_000, r0_ohms=0)


def test_curve_fit_ppm_is_monotonically_decreasing_in_ratio() -> None:
    # Higher Rs/R0 means less gas present, so estimated ppm should fall as the
    # ratio rises -- this is the defining shape of the datasheet curve.
    low_ratio_ppm = mq_calc.MQ7_CO_CURVE.ppm(0.5)
    high_ratio_ppm = mq_calc.MQ7_CO_CURVE.ppm(2.0)
    assert low_ratio_ppm > high_ratio_ppm


def test_curve_fit_rejects_non_positive_ratio() -> None:
    with pytest.raises(ValueError):
        mq_calc.MQ135_AIR_QUALITY_CURVE.ppm(0)
