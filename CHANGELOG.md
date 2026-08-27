# Changelog

All notable changes to this project are documented in this file. Format is
based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- `device-agent`: Python agent publishing MQ-7/MQ-135 telemetry over MQTT,
  with a hardware-free simulator sharing the exact same code path and
  message contract as real ADS1115 hardware.
- `ingestion-service`: MQTT-to-SQS bridge with JSON Schema validation,
  redelivery dedup, and retry/DLQ-aware forwarding.
- `processing-api`: .NET 10 ASP.NET Core service consuming the telemetry
  queue, persisting current/recent state to DynamoDB and historical batches
  to S3/MinIO, evaluating alert thresholds, publishing alerts over MQTT and
  Redis pub/sub, and serving a REST API + SignalR live-update hub.
- `dashboard`: React + TypeScript + Vite dashboard with a live device list,
  chart, alert banner, and history table.
- Shared message contracts (`contracts/schemas/*.json`) for telemetry,
  commands, and alerts, validated independently by both the Python and .NET
  services.
- Local-first infrastructure via `docker-compose.yml`: Mosquitto, LocalStack
  (SQS), DynamoDB Local, MinIO, Redis, OpenTelemetry Collector, Prometheus,
  Grafana -- no hosted account required to run the full system.
- `infra/terraform`: AWS provider modules for IoT Core routing, SQS+DLQ,
  DynamoDB tables, S3, and least-privilege IAM (validated with `fmt`/
  `validate`; never applied by this project).
- Full documentation set under `docs/` (architecture, device protocol, MQTT
  topics, calibration/limitations, security, observability, runbook,
  troubleshooting, API reference with a generated OpenAPI spec, data model,
  ADRs, account activation checklist).
- 59 passing tests across the four services (21 pytest, 10 pytest, 15 xUnit,
  13 Vitest) -- see [docs/testing.md](docs/testing.md).

### Known limitations

- No authentication on `processing-api`'s REST API or SignalR hub -- see
  [docs/security.md](docs/security.md).
- No alert deduplication/hysteresis -- a sustained threshold breach raises a
  new alert on every reading -- see [docs/runbook.md](docs/runbook.md).
- AWS IoT Core mutual-TLS client certificate wiring in `device-agent` is
  documented but not implemented/tested against a real endpoint -- see
  [docs/account-activation-checklist.md](docs/account-activation-checklist.md).
