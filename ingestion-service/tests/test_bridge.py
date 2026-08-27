from typing import Any

from ingestion_service.bridge import TelemetryBridge


class _FakeForwarder:
    def __init__(self) -> None:
        self.sent: list[dict[str, Any]] = []

    def send(self, message: dict[str, Any]) -> str:
        self.sent.append(message)
        return f"fake-message-id-{len(self.sent)}"


def _telemetry(device_id: str = "sim-001", sequence: int = 1) -> dict[str, Any]:
    return {
        "schema_version": "1.0",
        "device_id": device_id,
        "timestamp": "2026-01-01T00:00:00.000Z",
        "sequence": sequence,
        "source": "simulator",
        "readings": {
            "co_ppm": 1.2,
            "air_quality_index_raw": 45.0,
            "rs_ro_ratio_co": 1.5,
            "rs_ro_ratio_air_quality": 1.1,
            "temperature_celsius": None,
            "humidity_percent": None,
        },
    }


def test_valid_telemetry_is_forwarded() -> None:
    forwarder = _FakeForwarder()
    bridge = TelemetryBridge(forwarder)

    bridge.handle_telemetry("devices/sim-001/telemetry", _telemetry())

    assert forwarder.sent == [_telemetry()]
    assert bridge.forwarded_count == 1
    assert bridge.rejected_count == 0


def test_invalid_telemetry_is_rejected_not_forwarded() -> None:
    forwarder = _FakeForwarder()
    bridge = TelemetryBridge(forwarder)

    bad_payload = _telemetry()
    del bad_payload["device_id"]

    bridge.handle_telemetry("devices/sim-001/telemetry", bad_payload)

    assert forwarder.sent == []
    assert bridge.rejected_count == 1
    assert bridge.forwarded_count == 0


def test_duplicate_sequence_is_dropped_not_forwarded_twice() -> None:
    forwarder = _FakeForwarder()
    bridge = TelemetryBridge(forwarder)

    message = _telemetry(sequence=7)
    bridge.handle_telemetry("devices/sim-001/telemetry", message)
    bridge.handle_telemetry("devices/sim-001/telemetry", message)  # redelivery

    assert len(forwarder.sent) == 1
    assert bridge.forwarded_count == 1
    assert bridge.duplicate_count == 1


def test_different_devices_are_both_forwarded() -> None:
    forwarder = _FakeForwarder()
    bridge = TelemetryBridge(forwarder)

    bridge.handle_telemetry("devices/sim-001/telemetry", _telemetry(device_id="sim-001"))
    bridge.handle_telemetry("devices/sim-002/telemetry", _telemetry(device_id="sim-002"))

    assert len(forwarder.sent) == 2
    assert bridge.forwarded_count == 2
