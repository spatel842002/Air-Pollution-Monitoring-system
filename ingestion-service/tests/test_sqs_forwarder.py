import boto3
import pytest
from moto import mock_aws

from ingestion_service.config import IngestionConfig
from ingestion_service.sqs_forwarder import SqsForwarder


@pytest.fixture
def sqs_config() -> IngestionConfig:
    return IngestionConfig(
        mqtt_host="localhost",
        mqtt_port=1883,
        mqtt_username=None,
        mqtt_password=None,
        mqtt_tls=False,
        aws_region="us-east-1",
        sqs_endpoint_url=None,  # moto intercepts real AWS endpoints
        sqs_queue_url="placeholder",  # replaced with the real moto queue URL below
        aws_access_key_id="testing",
        aws_secret_access_key="testing",
    )


@mock_aws
def test_send_delivers_message_to_the_queue(sqs_config: IngestionConfig) -> None:
    client = boto3.client("sqs", region_name="us-east-1")
    queue_url = client.create_queue(QueueName="telemetry-test")["QueueUrl"]

    config = IngestionConfig(**{**sqs_config.__dict__, "sqs_queue_url": queue_url})
    forwarder = SqsForwarder(config)

    message_id = forwarder.send({"device_id": "sim-001", "sequence": 1})

    assert message_id
    received = client.receive_message(QueueUrl=queue_url, MessageAttributeNames=["device_id"])
    assert len(received["Messages"]) == 1
    assert received["Messages"][0]["MessageAttributes"]["device_id"]["StringValue"] == "sim-001"
