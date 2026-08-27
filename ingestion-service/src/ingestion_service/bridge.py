from __future__ import annotations

import logging
from typing import Any, Protocol

from jsonschema.exceptions import ValidationError

from .dedup import SeenMessageCache
from .schemas import validate_message

logger = logging.getLogger(__name__)

TELEMETRY_TOPIC_FILTER = "devices/+/telemetry"


class Forwarder(Protocol):
    def send(self, message: dict[str, Any]) -> str: ...


class TelemetryBridge:
    """Validates and deduplicates telemetry received from MQTT, then forwards
    it to the configured queue. Kept independent of the MQTT/SQS transport
    classes so it can be unit tested with fakes.
    """

    def __init__(self, forwarder: Forwarder, dedup_cache: SeenMessageCache | None = None) -> None:
        self._forwarder = forwarder
        self._dedup_cache = dedup_cache or SeenMessageCache()
        self.forwarded_count = 0
        self.rejected_count = 0
        self.duplicate_count = 0

    def handle_telemetry(self, topic: str, payload: dict[str, Any]) -> None:
        try:
            validate_message("telemetry.schema.json", payload)
        except ValidationError as exc:
            self.rejected_count += 1
            logger.warning("Rejecting invalid telemetry on %s: %s", topic, exc.message)
            return

        device_id = payload["device_id"]
        sequence = payload["sequence"]
        if self._dedup_cache.seen_before(device_id, sequence):
            self.duplicate_count += 1
            logger.info(
                "Dropping duplicate telemetry device_id=%s sequence=%s", device_id, sequence
            )
            return

        message_id = self._forwarder.send(payload)
        self.forwarded_count += 1
        logger.debug(
            "Forwarded telemetry device_id=%s sequence=%s sqs_message_id=%s",
            device_id,
            sequence,
            message_id,
        )
