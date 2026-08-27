# ADR-0003: SQS buffer between MQTT ingestion and processing

## Status

Accepted

## Context

`processing-api` could subscribe to MQTT directly instead of consuming from
a queue. That would remove `ingestion-service` as a separate component.

## Decision

Keep a durable SQS queue (with a DLQ) between MQTT ingestion and
`processing-api`, populated by the dedicated `ingestion-service`.

## Consequences

- **Backpressure and durability**: if `processing-api` is down or slow, MQTT
  messages aren't lost (a QoS-1 MQTT session buffers only briefly and only
  for a connected client) -- they sit safely in SQS until a consumer is
  available.
- **Independent scaling**: `processing-api` can run multiple replicas
  consuming the same queue without needing multiple independent MQTT
  subscriptions (which would each receive every message, requiring
  application-level dedup) -- SQS already load-balances delivery across
  consumers.
- **A poison message can't wedge processing forever**: the redrive policy
  moves a message that fails repeatedly to `telemetry-dlq` after
  `TELEMETRY_DLQ_MAX_RECEIVE_COUNT` attempts (see
  [docs/data-model.md](../data-model.md)), instead of blocking every
  message behind it or crash-looping the consumer.
- **Cost of an extra hop**: one more component (`ingestion-service`), one
  more schema-validation point (arguably a benefit -- see
  [ADR-0001](0001-mqtt-broker-and-topic-taxonomy.md)'s note on why this
  stays even though IoT Core's topic rule could route straight to SQS in
  production), and slightly higher end-to-end latency than a direct
  MQTT-to-processor path. Judged worth it for the durability and scaling
  properties above.
