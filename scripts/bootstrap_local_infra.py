#!/usr/bin/env python3
"""Provisions the local AWS-compatible infrastructure this project needs:

  * an SQS telemetry queue + dead-letter queue (on LocalStack) with a
    redrive policy, matching infra/terraform's production equivalent
  * two DynamoDB tables: device_readings and device_alerts (on DynamoDB
    Local)
  * an S3 bucket for historical telemetry batches (on MinIO)

Idempotent: safe to run every time docker-compose starts. Intended to run as
the one-shot `bootstrap` service in docker-compose.yml, after its
dependencies are healthy and before ingestion-service/processing-api start.
"""

from __future__ import annotations

import json
import os
import sys
import time

import boto3
from botocore.exceptions import ClientError

SQS_ENDPOINT_URL = os.environ.get("SQS_ENDPOINT_URL", "http://localhost:4566")
DYNAMODB_ENDPOINT_URL = os.environ.get("DYNAMODB_ENDPOINT_URL", "http://localhost:8000")
S3_ENDPOINT_URL = os.environ.get("S3_ENDPOINT_URL", "http://localhost:9000")
AWS_REGION = os.environ.get("AWS_REGION", "us-east-1")

QUEUE_NAME = os.environ.get("TELEMETRY_QUEUE_NAME", "telemetry")
DLQ_NAME = os.environ.get("TELEMETRY_DLQ_NAME", "telemetry-dlq")
MAX_RECEIVE_COUNT = int(os.environ.get("TELEMETRY_DLQ_MAX_RECEIVE_COUNT", "5"))

READINGS_TABLE = os.environ.get("DYNAMODB_TABLE_READINGS", "device_readings")
ALERTS_TABLE = os.environ.get("DYNAMODB_TABLE_ALERTS", "device_alerts")

S3_BUCKET = os.environ.get("S3_HISTORICAL_BUCKET", "apms-historical-telemetry")
S3_ACCESS_KEY = os.environ.get("MINIO_ROOT_USER", "minioadmin")
S3_SECRET_KEY = os.environ.get("MINIO_ROOT_PASSWORD", "minioadmin")


def wait_for(name: str, probe, attempts: int = 30, delay_seconds: float = 2.0) -> None:
    for attempt in range(1, attempts + 1):
        try:
            probe()
            print(f"[bootstrap] {name} is reachable")
            return
        except Exception as exc:  # noqa: BLE001 - genuinely want to retry on anything
            if attempt == attempts:
                print(f"[bootstrap] giving up waiting for {name}: {exc}", file=sys.stderr)
                raise
            time.sleep(delay_seconds)


def bootstrap_sqs() -> None:
    client = boto3.client(
        "sqs",
        endpoint_url=SQS_ENDPOINT_URL,
        region_name=AWS_REGION,
        aws_access_key_id="test",
        aws_secret_access_key="test",
    )
    wait_for("LocalStack SQS", lambda: client.list_queues())

    dlq_url = client.create_queue(QueueName=DLQ_NAME)["QueueUrl"]
    dlq_arn = client.get_queue_attributes(QueueUrl=dlq_url, AttributeNames=["QueueArn"])[
        "Attributes"
    ]["QueueArn"]

    redrive_policy = json.dumps({"deadLetterTargetArn": dlq_arn, "maxReceiveCount": MAX_RECEIVE_COUNT})
    main_queue = client.create_queue(
        QueueName=QUEUE_NAME,
        Attributes={
            "RedrivePolicy": redrive_policy,
            "VisibilityTimeout": "30",
        },
    )
    print(f"[bootstrap] SQS queue ready: {main_queue['QueueUrl']} (DLQ: {dlq_url})")


def bootstrap_dynamodb() -> None:
    client = boto3.client(
        "dynamodb",
        endpoint_url=DYNAMODB_ENDPOINT_URL,
        region_name=AWS_REGION,
        aws_access_key_id="test",
        aws_secret_access_key="test",
    )
    wait_for("DynamoDB Local", lambda: client.list_tables())

    existing = set(client.list_tables()["TableNames"])

    if READINGS_TABLE not in existing:
        client.create_table(
            TableName=READINGS_TABLE,
            AttributeDefinitions=[
                {"AttributeName": "device_id", "AttributeType": "S"},
                {"AttributeName": "timestamp", "AttributeType": "S"},
            ],
            KeySchema=[
                {"AttributeName": "device_id", "KeyType": "HASH"},
                {"AttributeName": "timestamp", "KeyType": "RANGE"},
            ],
            BillingMode="PAY_PER_REQUEST",
        )
        print(f"[bootstrap] created DynamoDB table {READINGS_TABLE}")
    else:
        print(f"[bootstrap] DynamoDB table {READINGS_TABLE} already exists")

    if ALERTS_TABLE not in existing:
        client.create_table(
            TableName=ALERTS_TABLE,
            AttributeDefinitions=[
                {"AttributeName": "device_id", "AttributeType": "S"},
                {"AttributeName": "raised_at_alert_id", "AttributeType": "S"},
            ],
            KeySchema=[
                {"AttributeName": "device_id", "KeyType": "HASH"},
                {"AttributeName": "raised_at_alert_id", "KeyType": "RANGE"},
            ],
            BillingMode="PAY_PER_REQUEST",
        )
        print(f"[bootstrap] created DynamoDB table {ALERTS_TABLE}")
    else:
        print(f"[bootstrap] DynamoDB table {ALERTS_TABLE} already exists")


def bootstrap_s3() -> None:
    client = boto3.client(
        "s3",
        endpoint_url=S3_ENDPOINT_URL,
        region_name=AWS_REGION,
        aws_access_key_id=S3_ACCESS_KEY,
        aws_secret_access_key=S3_SECRET_KEY,
    )
    wait_for("MinIO", lambda: client.list_buckets())

    try:
        client.head_bucket(Bucket=S3_BUCKET)
        print(f"[bootstrap] S3 bucket {S3_BUCKET} already exists")
    except ClientError:
        client.create_bucket(Bucket=S3_BUCKET)
        print(f"[bootstrap] created S3 bucket {S3_BUCKET}")


def main() -> None:
    bootstrap_sqs()
    bootstrap_dynamodb()
    bootstrap_s3()
    print("[bootstrap] local infrastructure ready")


if __name__ == "__main__":
    main()
