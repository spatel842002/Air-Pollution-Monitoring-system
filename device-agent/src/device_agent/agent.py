from __future__ import annotations

import logging
import time
from datetime import UTC, datetime
from typing import Any

from . import mq_calc
from .config import DeviceAgentConfig
from .mqtt_client import MqttPublisher
from .schemas import validate_message
from .sensors.base import VoltageSource
from .topics import commands_topic, telemetry_topic

logger = logging.getLogger(__name__)

CO_CHANNEL = 0
AIR_QUALITY_CHANNEL = 1


def _utc_timestamp() -> str:
    return datetime.now(UTC).strftime("%Y-%m-%dT%H:%M:%S.%f")[:-3] + "Z"


class DeviceAgent:
    """Publishes telemetry.schema.json messages on a fixed interval and reacts
    to command.schema.json messages (start/stop/set_publish_interval) received
    on the device's command topic. Identical logic regardless of whether
    voltage_source is real hardware or the simulator.
    """

    def __init__(
        self,
        config: DeviceAgentConfig,
        voltage_source: VoltageSource,
        mqtt: MqttPublisher,
        source_label: str,
    ) -> None:
        self._config = config
        self._voltage_source = voltage_source
        self._mqtt = mqtt
        self._source_label = source_label
        self._sequence = 0
        self._running = True
        self._publish_interval = config.publish_interval_seconds
        self._last_command_id: str | None = None

    def build_reading(self) -> dict[str, Any]:
        v_co = self._voltage_source.read_volts(CO_CHANNEL)
        v_air = self._voltage_source.read_volts(AIR_QUALITY_CHANNEL)

        rs_co = mq_calc.compute_rs(v_co, self._config.v_supply, self._config.r_load_ohms)
        rs_air = mq_calc.compute_rs(v_air, self._config.v_supply, self._config.r_load_ohms)

        ratio_co = mq_calc.rs_ro_ratio(rs_co, self._config.r0_co_ohms)
        ratio_air = mq_calc.rs_ro_ratio(rs_air, self._config.r0_air_quality_ohms)

        co_ppm = mq_calc.MQ7_CO_CURVE.ppm(ratio_co)
        air_quality_raw = mq_calc.MQ135_AIR_QUALITY_CURVE.ppm(ratio_air)

        self._sequence += 1
        message: dict[str, Any] = {
            "schema_version": "1.0",
            "device_id": self._config.device_id,
            "timestamp": _utc_timestamp(),
            "sequence": self._sequence,
            "source": self._source_label,
            "readings": {
                "co_ppm": round(co_ppm, 3),
                "air_quality_index_raw": round(air_quality_raw, 3),
                "rs_ro_ratio_co": round(ratio_co, 4),
                "rs_ro_ratio_air_quality": round(ratio_air, 4),
                "temperature_celsius": None,
                "humidity_percent": None,
            },
        }
        validate_message("telemetry.schema.json", message)
        return message

    def handle_command(self, payload: dict[str, Any]) -> None:
        try:
            validate_message("command.schema.json", payload)
        except Exception:
            logger.warning(
                "Ignoring invalid command payload on %s",
                commands_topic(self._config.device_id),
            )
            return

        command_id = payload.get("command_id")
        if command_id is not None and command_id == self._last_command_id:
            logger.info("Ignoring duplicate command_id=%s", command_id)
            return
        self._last_command_id = command_id

        action = payload["action"]
        if action == "start":
            self._running = True
            logger.info("Command received: start")
        elif action == "stop":
            self._running = False
            logger.info("Command received: stop")
        elif action == "set_publish_interval":
            interval = payload["parameters"]["publish_interval_seconds"]
            self._publish_interval = float(interval)
            logger.info("Command received: set_publish_interval=%.2fs", interval)
        else:
            logger.warning("Unknown command action: %s", action)

    def run_forever(self) -> None:
        self._mqtt.connect()
        self._mqtt.subscribe_json(commands_topic(self._config.device_id), self.handle_command)
        logger.info(
            "device-agent started device_id=%s source=%s interval=%.1fs",
            self._config.device_id,
            self._source_label,
            self._publish_interval,
        )
        try:
            while True:
                if self._running:
                    message = self.build_reading()
                    self._mqtt.publish_json(telemetry_topic(self._config.device_id), message)
                    logger.debug("Published telemetry seq=%s", message["sequence"])
                time.sleep(self._publish_interval)
        except KeyboardInterrupt:
            logger.info("Shutting down device-agent")
        finally:
            self._mqtt.disconnect()


__all__ = ["DeviceAgent"]
