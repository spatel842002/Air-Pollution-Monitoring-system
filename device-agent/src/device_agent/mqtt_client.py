from __future__ import annotations

import json
import logging
from collections.abc import Callable
from typing import Any

import paho.mqtt.client as mqtt

logger = logging.getLogger(__name__)


class MqttPublisher:
    """Thin wrapper around paho-mqtt for JSON publish/subscribe.

    Used by both the hardware agent and the simulator so the transport layer
    is provably identical for both, and by ingestion-service for the
    subscriber side of the same broker.
    """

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
        self._client.loop_start()

    def disconnect(self) -> None:
        self._client.loop_stop()
        self._client.disconnect()

    def publish_json(self, topic: str, payload: dict[str, Any], qos: int = 1) -> None:
        self._client.publish(topic, json.dumps(payload), qos=qos)

    def subscribe_json(
        self,
        topic: str,
        handler: Callable[[dict[str, Any]], None],
        qos: int = 1,
    ) -> None:
        def _on_message(_client: Any, _userdata: Any, msg: Any) -> None:
            try:
                data = json.loads(msg.payload.decode("utf-8"))
            except (json.JSONDecodeError, UnicodeDecodeError):
                logger.warning("Discarding malformed message on topic %s", msg.topic)
                return
            handler(data)

        self._client.message_callback_add(topic, _on_message)
        self._client.subscribe(topic, qos=qos)
