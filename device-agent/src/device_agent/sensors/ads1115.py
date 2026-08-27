from __future__ import annotations

from .base import VoltageSource


class Ads1115VoltageSource(VoltageSource):
    """Reads real voltages from an ADS1115 16-bit ADC over I2C.

    Requires adafruit-circuitpython-ads1x15 and adafruit-blinka (see
    requirements-hardware.txt), which need real I2C hardware (a Raspberry Pi
    with I2C enabled) to import successfully. This class is only imported when
    device-agent is started with --mode hardware; the simulator path never
    touches it, so the package still imports cleanly on any dev machine.
    """

    def __init__(self, i2c_address: int = 0x48, gain: float = 1.0) -> None:
        try:
            import board
            import busio
            from adafruit_ads1x15.ads1115 import ADS1115
            from adafruit_ads1x15.analog_in import AnalogIn
        except ImportError as exc:
            raise RuntimeError(
                "ADS1115 hardware libraries are not installed. Install with "
                "'pip install -r requirements-hardware.txt' on a Raspberry Pi "
                "with I2C enabled, or run device-agent with --mode simulate."
            ) from exc

        i2c = busio.I2C(board.SCL, board.SDA)
        self._ads = ADS1115(i2c, address=i2c_address, gain=gain)
        self._analog_in_cls = AnalogIn

    def read_volts(self, channel: int) -> float:
        analog_in = self._analog_in_cls(self._ads, channel)
        return float(analog_in.voltage)
