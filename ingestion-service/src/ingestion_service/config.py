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


@dataclass(frozen=True)
class IngestionConfig:
    mqtt_host: str
    mqtt_port: int
    mqtt_username: str | None
    mqtt_password: str | None
    mqtt_tls: bool
    aws_region: str
    sqs_endpoint_url: str | None
    sqs_queue_url: str
    aws_access_key_id: str | None
    aws_secret_access_key: str | None

    @staticmethod
    def from_env() -> IngestionConfig:
        return IngestionConfig(
            mqtt_host=os.environ.get("MQTT_HOST", "localhost"),
            mqtt_port=int(os.environ.get("MQTT_PORT", "1883")),
            mqtt_username=os.environ.get("MQTT_USERNAME") or None,
            mqtt_password=os.environ.get("MQTT_PASSWORD") or None,
            mqtt_tls=os.environ.get("MQTT_TLS", "false").strip().lower() == "true",
            aws_region=os.environ.get("AWS_REGION", "us-east-1"),
            # Set to the LocalStack endpoint (e.g. http://localhost:4566) for local
            # development. Leave unset in production to use real AWS SQS.
            sqs_endpoint_url=os.environ.get("SQS_ENDPOINT_URL") or None,
            sqs_queue_url=_require("TELEMETRY_QUEUE_URL"),
            aws_access_key_id=os.environ.get("AWS_ACCESS_KEY_ID") or None,
            aws_secret_access_key=os.environ.get("AWS_SECRET_ACCESS_KEY") or None,
        )
