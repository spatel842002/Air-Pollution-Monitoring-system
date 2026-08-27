from __future__ import annotations

from abc import ABC, abstractmethod


class VoltageSource(ABC):
    """Abstraction over an ADC channel returning volts.

    Implemented by real ADS1115 hardware (sensors/ads1115.py) and by the
    hardware-free simulator (sensors/simulator_sensor.py), so the rest of the
    agent -- and every telemetry message it produces -- is identical regardless
    of which one is wired in.
    """

    @abstractmethod
    def read_volts(self, channel: int) -> float: ...
