from __future__ import annotations

import json
import logging
from typing import Any

import boto3
from botocore.config import Config

from .config import IngestionConfig

logger = logging.getLogger(__name__)


class SqsForwarder:
    """Forwards validated telemetry messages to an SQS-compatible queue.

    Retries are handled by botocore's built-in "standard" retry mode (bounded
    exponential backoff with jitter). If a message still cannot be delivered
    after those retries, boto3 raises and the caller is responsible for not
    losing the message (see bridge.py, which leaves it unacked on the broker
    so it will be redelivered). Poison messages that fail repeatedly at the
    consumer side are handled by the queue's own redrive policy, which moves
    them to the telemetry DLQ after maxReceiveCount -- see
    infra/terraform and scripts/bootstrap_local_infra.py for how that queue
    and its DLQ are provisioned.
    """

    def __init__(self, config: IngestionConfig) -> None:
        boto_config = Config(retries={"max_attempts": 5, "mode": "standard"})
        self._client = boto3.client(
            "sqs",
            region_name=config.aws_region,
            endpoint_url=config.sqs_endpoint_url,
            aws_access_key_id=config.aws_access_key_id,
            aws_secret_access_key=config.aws_secret_access_key,
            config=boto_config,
        )
        self._queue_url = config.sqs_queue_url

    def send(self, message: dict[str, Any]) -> str:
        response = self._client.send_message(
            QueueUrl=self._queue_url,
            MessageBody=json.dumps(message),
            MessageAttributes={
                "device_id": {"DataType": "String", "StringValue": message["device_id"]},
            },
        )
        message_id: str = response["MessageId"]
        return message_id
