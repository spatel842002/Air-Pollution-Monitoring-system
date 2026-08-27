import pytest
from jsonschema.exceptions import ValidationError

from device_agent.schemas import validate_message


def _valid_telemetry() -> dict:
    return {
        "schema_version": "1.0",
        "device_id": "sim-001",
        "timestamp": "2026-01-01T00:00:00.000Z",
        "sequence": 1,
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


def test_valid_telemetry_message_passes() -> None:
    validate_message("telemetry.schema.json", _valid_telemetry())


def test_telemetry_message_rejects_unknown_field() -> None:
    payload = _valid_telemetry()
    payload["unexpected_field"] = "nope"
    with pytest.raises(ValidationError):
        validate_message("telemetry.schema.json", payload)


def test_telemetry_message_rejects_bad_device_id() -> None:
    payload = _valid_telemetry()
    payload["device_id"] = "!! not valid !!"
    with pytest.raises(ValidationError):
        validate_message("telemetry.schema.json", payload)


def test_telemetry_message_rejects_negative_co_ppm() -> None:
    payload = _valid_telemetry()
    payload["readings"]["co_ppm"] = -5
    with pytest.raises(ValidationError):
        validate_message("telemetry.schema.json", payload)


def test_valid_start_command_passes() -> None:
    validate_message(
        "command.schema.json",
        {
            "schema_version": "1.0",
            "command_id": "cmd-1",
            "issued_at": "2026-01-01T00:00:00.000Z",
            "action": "start",
        },
    )


def test_set_publish_interval_requires_parameters() -> None:
    with pytest.raises(ValidationError):
        validate_message(
            "command.schema.json",
            {
                "schema_version": "1.0",
                "command_id": "cmd-2",
                "issued_at": "2026-01-01T00:00:00.000Z",
                "action": "set_publish_interval",
            },
        )


def test_valid_alert_message_passes() -> None:
    validate_message(
        "alert.schema.json",
        {
            "schema_version": "1.0",
            "alert_id": "alert-1",
            "device_id": "sim-001",
            "raised_at": "2026-01-01T00:00:00.000Z",
            "severity": "critical",
            "rule": "co_ppm_high",
            "metric": "co_ppm",
            "value": 42.0,
            "threshold": 35.0,
        },
    )
