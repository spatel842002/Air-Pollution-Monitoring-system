from __future__ import annotations

import json
import logging
from collections.abc import Callable
from typing import Any

import paho.mqtt.client as mqtt

logger = logging.getLogger(__name__)


class MqttSubscriber:
    """Thin wrapper around paho-mqtt for subscribing to a wildcard telemetry topic."""

    def __init__(
        self,
        host: str,
        port: int,
        client_id: str,
        username: str | None = None,
        password: str | None = None,
        use_tls: bool = False,
    ) -> None:
        self._client = mqtt.Client(
            client_id=client_id,
            protocol=mqtt.MQTTv5,
            callback_api_version=mqtt.CallbackAPIVersion.VERSION2,
        )
        if username:
            self._client.username_pw_set(username, password)
        if use_tls:
            self._client.tls_set()
        self._host = host
        self._port = port

    def connect(self, keepalive: int = 60) -> None:
        self._client.connect(self._host, self._port, keepalive)

    def subscribe_json(
        self,
        topic_filter: str,
        handler: Callable[[str, dict[str, Any]], None],
        qos: int = 1,
    ) -> None:
        def _on_message(_client: Any, _userdata: Any, msg: Any) -> None:
            try:
                data = json.loads(msg.payload.decode("utf-8"))
            except (json.JSONDecodeError, UnicodeDecodeError):
                logger.warning("Discarding malformed message on topic %s", msg.topic)
                return
            handler(msg.topic, data)

        self._client.on_message = _on_message
        self._client.subscribe(topic_filter, qos=qos)

    def loop_forever(self) -> None:
        self._client.loop_forever()
