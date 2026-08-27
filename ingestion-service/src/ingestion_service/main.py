from __future__ import annotations

import argparse
import logging

from .bridge import TELEMETRY_TOPIC_FILTER, TelemetryBridge
from .config import IngestionConfig
from .mqtt_subscriber import MqttSubscriber
from .sqs_forwarder import SqsForwarder


def main() -> None:
    parser = argparse.ArgumentParser(prog="ingestion-service")
    parser.add_argument("--log-level", default="INFO")
    args = parser.parse_args()

    logging.basicConfig(
        level=args.log_level,
        format="%(asctime)s %(levelname)s %(name)s: %(message)s",
    )
    logger = logging.getLogger(__name__)

    config = IngestionConfig.from_env()
    forwarder = SqsForwarder(config)
    bridge = TelemetryBridge(forwarder)

    subscriber = MqttSubscriber(
        host=config.mqtt_host,
        port=config.mqtt_port,
        client_id="ingestion-service",
        username=config.mqtt_username,
        password=config.mqtt_password,
        use_tls=config.mqtt_tls,
    )
    subscriber.connect()
    subscriber.subscribe_json(TELEMETRY_TOPIC_FILTER, bridge.handle_telemetry)
    logger.info("ingestion-service subscribed to %s, forwarding to SQS", TELEMETRY_TOPIC_FILTER)
    subscriber.loop_forever()


if __name__ == "__main__":
    main()
