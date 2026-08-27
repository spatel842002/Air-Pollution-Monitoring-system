"""MQTT topic taxonomy. Start/stop commands, telemetry, and alerts are always on
separate topics per device -- see docs/mqtt-topics.md."""

from __future__ import annotations


def telemetry_topic(device_id: str) -> str:
    return f"devices/{device_id}/telemetry"


def commands_topic(device_id: str) -> str:
    return f"devices/{device_id}/commands"


def alerts_topic(device_id: str) -> str:
    return f"devices/{device_id}/alerts"
