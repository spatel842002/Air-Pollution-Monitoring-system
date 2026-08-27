from __future__ import annotations

from collections import OrderedDict


class SeenMessageCache:
    """Bounded LRU set of (device_id, sequence) keys already forwarded.

    MQTT QoS 1 and SQS at-least-once delivery can both redeliver a message.
    Since every telemetry reading carries a per-device monotonic `sequence`,
    a small in-memory window is enough to drop exact redeliveries without
    needing a shared/persistent dedup store for this demo-scale system.
    """

    def __init__(self, max_size: int = 10_000) -> None:
        self._max_size = max_size
        self._seen: OrderedDict[tuple[str, int], None] = OrderedDict()

    def seen_before(self, device_id: str, sequence: int) -> bool:
        key = (device_id, sequence)
        if key in self._seen:
            self._seen.move_to_end(key)
            return True
        self._seen[key] = None
        if len(self._seen) > self._max_size:
            self._seen.popitem(last=False)
        return False
