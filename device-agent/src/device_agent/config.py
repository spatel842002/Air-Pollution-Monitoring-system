from __future__ import annotations

import os
from dataclasses import dataclass


class ConfigError(RuntimeError):
    """Raised when required configuration is missing or invalid at startup."""


def _require(name: str) -> str:
    value = os.environ.get(name)
    if not value:
        raise ConfigError(f"Missing required environment variable: {name}")
    return value


def _float(name: str, default: float) -> float:
    raw = os.environ.get(name)
    if raw is None or raw == "":
        return default
    try:
        return float(raw)
    except ValueError as exc:
        raise ConfigError(f"Environment variable {name}={raw!r} is not a valid number") from exc


@dataclass(frozen=True)
class DeviceAgentConfig:
    device_id: str
    mqtt_host: str
    mqtt_port: int
    mqtt_username: str | None
    mqtt_password: str | None
    mqtt_tls: bool
    publish_interval_seconds: float
    r0_co_ohms: float
    r0_air_quality_ohms: float
    v_supply: float
    r_load_ohms: float

    @staticmethod
    def from_env() -> DeviceAgentConfig:
        return DeviceAgentConfig(
            device_id=_require("DEVICE_ID"),
            mqtt_host=os.environ.get("MQTT_HOST", "localhost"),
            mqtt_port=int(os.environ.get("MQTT_PORT", "1883")),
            mqtt_username=os.environ.get("MQTT_USERNAME") or None,
            mqtt_password=os.environ.get("MQTT_PASSWORD") or None,
            mqtt_tls=os.environ.get("MQTT_TLS", "false").strip().lower() == "true",
            publish_interval_seconds=_float("PUBLISH_INTERVAL_SECONDS", 5.0),
            r0_co_ohms=_float("SENSOR_R0_CO_OHMS", 10000.0),
            r0_air_quality_ohms=_float("SENSOR_R0_AIR_QUALITY_OHMS", 10000.0),
            v_supply=_float("SENSOR_V_SUPPLY_VOLTS", 5.0),
            r_load_ohms=_float("SENSOR_R_LOAD_OHMS", 10000.0),
        )
