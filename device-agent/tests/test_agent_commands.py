from unittest.mock import MagicMock

import pytest

from device_agent.agent import DeviceAgent
from device_agent.config import DeviceAgentConfig
from device_agent.sensors.base import VoltageSource


class _FixedVoltageSource(VoltageSource):
    def __init__(self, volts: float = 2.0) -> None:
        self._volts = volts

    def read_volts(self, channel: int) -> float:
        return self._volts


@pytest.fixture
def config() -> DeviceAgentConfig:
    return DeviceAgentConfig(
        device_id="test-device",
        mqtt_host="localhost",
        mqtt_port=1883,
        mqtt_username=None,
        mqtt_password=None,
        mqtt_tls=False,
        publish_interval_seconds=5.0,
        r0_co_ohms=10_000.0,
        r0_air_quality_ohms=10_000.0,
        v_supply=5.0,
        r_load_ohms=10_000.0,
    )


def _make_agent(config: DeviceAgentConfig) -> DeviceAgent:
    return DeviceAgent(config, _FixedVoltageSource(), MagicMock(), source_label="simulator")


def test_build_reading_produces_schema_valid_message(config: DeviceAgentConfig) -> None:
    agent = _make_agent(config)
    message = agent.build_reading()
    assert message["device_id"] == "test-device"
    assert message["source"] == "simulator"
    assert message["sequence"] == 1
    assert message["readings"]["co_ppm"] > 0


def test_sequence_increments_across_readings(config: DeviceAgentConfig) -> None:
    agent = _make_agent(config)
    first = agent.build_reading()
    second = agent.build_reading()
    assert second["sequence"] == first["sequence"] + 1


def test_stop_command_pauses_publishing(config: DeviceAgentConfig) -> None:
    agent = _make_agent(config)
    assert agent._running is True
    agent.handle_command(
        {
            "schema_version": "1.0",
            "command_id": "cmd-1",
            "issued_at": "2026-01-01T00:00:00.000Z",
            "action": "stop",
        }
    )
    assert agent._running is False


def test_start_command_resumes_publishing(config: DeviceAgentConfig) -> None:
    agent = _make_agent(config)
    agent._running = False
    agent.handle_command(
        {
            "schema_version": "1.0",
            "command_id": "cmd-2",
            "issued_at": "2026-01-01T00:00:00.000Z",
            "action": "start",
        }
    )
    assert agent._running is True


def test_set_publish_interval_command_updates_interval(config: DeviceAgentConfig) -> None:
    agent = _make_agent(config)
    agent.handle_command(
        {
            "schema_version": "1.0",
            "command_id": "cmd-3",
            "issued_at": "2026-01-01T00:00:00.000Z",
            "action": "set_publish_interval",
            "parameters": {"publish_interval_seconds": 1.5},
        }
    )
    assert agent._publish_interval == 1.5


def test_immediate_duplicate_command_id_is_ignored(config: DeviceAgentConfig) -> None:
    # MQTT QoS 1 can redeliver the same message; the agent dedups by tracking
    # the most recently applied command_id and skipping an exact repeat of it.
    agent = _make_agent(config)
    command = {
        "schema_version": "1.0",
        "command_id": "cmd-dup",
        "issued_at": "2026-01-01T00:00:00.000Z",
        "action": "stop",
    }
    agent.handle_command(command)
    assert agent._running is False

    agent._running = True  # simulate something else having resumed it
    agent.handle_command(command)  # redelivery of the same command_id
    assert agent._running is True


def test_invalid_command_payload_is_ignored(config: DeviceAgentConfig) -> None:
    agent = _make_agent(config)
    agent.handle_command({"garbage": True})
    assert agent._running is True
