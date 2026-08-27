from __future__ import annotations

import random

from .base import VoltageSource

_BASELINE_VOLTS = 1.2
_NOISE_VOLTS = 0.03
_PULLBACK_FACTOR = 0.1
_SPIKE_VOLTS = 1.8
_MIN_VOLTS = 0.05
_MAX_VOLTS = 4.9


class SimulatedVoltageSource(VoltageSource):
    """Generates plausible MQ-7/MQ-135 voltage-divider outputs without hardware.

    Each channel follows a bounded random walk around a clean-air baseline, with
    a low-probability spike so the alerting path can be exercised end-to-end in
    the local demo without waiting for real ambient pollution.
    """

    def __init__(self, spike_probability: float = 0.03, seed: int | None = None) -> None:
        self._spike_probability = spike_probability
        self._rng = random.Random(seed)
        self._state: dict[int, float] = {}

    def read_volts(self, channel: int) -> float:
        value = self._state.get(channel, _BASELINE_VOLTS)
        if self._rng.random() < self._spike_probability:
            value = value + _SPIKE_VOLTS
        else:
            value += self._rng.uniform(-_NOISE_VOLTS, _NOISE_VOLTS)
            value += (_BASELINE_VOLTS - value) * _PULLBACK_FACTOR
        value = max(_MIN_VOLTS, min(_MAX_VOLTS, value))
        self._state[channel] = value
        return value
