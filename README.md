# Air Pollution Monitoring System

A cloud-connected air-quality telemetry pipeline: Raspberry Pi (or a
hardware-free simulator sharing the exact same code path) publishes MQ-7/
MQ-135 sensor readings over MQTT; a Python bridge forwards them through a
durable, retryable queue; a .NET 10 service persists, evaluates alert
thresholds, and serves a live REST API + WebSocket feed; a React dashboard
visualizes it in real time. Runs entirely free and local via one
`docker compose` command -- no AWS account, no paid service, required to
develop or demo it.

![Dashboard showing a live chart, alert banner, and history table for a simulated device](docs/assets/dashboard-live-alert.png)

*Real screenshot of the running system -- simulated device `sim-001`
publishing telemetry through the full pipeline, with warning-level alerts
firing on the CO channel. See [docs/testing.md](docs/testing.md) for how
this was verified end-to-end.*

## What's actually implemented

- **`device-agent`** (Python): reads MQ-7 (CO) / MQ-135 (air quality) via an
  ADS1115 ADC, or runs a hardware-free simulator through the *identical*
  code path -- same Rs/R0 math, same message contract, same MQTT topics.
  Reacts to start/stop/publish-interval commands.
- **`ingestion-service`** (Python): validates telemetry against a shared
  JSON Schema, deduplicates redeliveries, forwards to an SQS-compatible
  queue with retry/DLQ handling.
- **`processing-api`** (C# / ASP.NET Core 10): consumes the queue, persists
  current + recent state to DynamoDB and historical batches to S3/MinIO,
  evaluates configurable alert thresholds, publishes alerts over MQTT and
  Redis pub/sub, and serves a REST API plus a SignalR hub for live dashboard
  updates (Redis-backed, so it scales horizontally).
- **`dashboard`** (React + TypeScript + Vite): device list, live chart,
  alert banner, history table, backed by polling + WebSocket push.
- **Full local infrastructure** via Docker Compose: Mosquitto (MQTT),
  LocalStack (SQS), DynamoDB Local, MinIO (S3), Redis, OpenTelemetry
  Collector, Prometheus, Grafana -- one command, no account.
- **Production wiring, not just local mocks**: every AWS client is built
  with an optional endpoint override; unset it and the same code talks to
  real AWS. `infra/terraform` defines the IoT Core routing, SQS+DLQ,
  DynamoDB tables, S3 bucket, and least-privilege IAM a real deployment
  needs (validated with `fmt`/`validate`, never applied -- no cost incurred).
- **59 passing tests** across all four services -- see
  [docs/testing.md](docs/testing.md) for the exact breakdown and commands.

## Architecture

```mermaid
flowchart LR
    agent["device-agent\n(hardware or simulator)"] -- MQTT --> mqtt[("Mosquitto /\nAWS IoT Core")]
    mqtt --> bridge["ingestion-service"]
    bridge -- validate + dedup --> sqs[("SQS + DLQ")]
    sqs --> worker["processing-api\n(.NET 10)"]
    worker --> ddb[("DynamoDB")]
    worker --> s3[("S3 / MinIO")]
    worker -- alerts --> mqtt
    worker -- pub/sub --> redis[("Redis")]
    redis --> hub["SignalR hub"]
    dash["dashboard (React)"] -- REST --> worker
    hub -- live updates --> dash
```

Full write-up, sequence of decisions, and known scale limitations:
[docs/architecture.md](docs/architecture.md) and [docs/adr/](docs/adr/).

## Stack

Python 3.11 - C# / ASP.NET Core 10 - React 19 / TypeScript / Vite - MQTT
(Mosquitto / AWS IoT Core) - AWS SQS (LocalStack) - DynamoDB - S3 (MinIO) -
Redis - SignalR - OpenTelemetry - Prometheus / Grafana - Docker Compose -
Terraform - pytest - xUnit - Vitest

## Quickstart

```bash
git clone https://github.com/spatel842002/Air-Pollution-Monitoring-system.git
cd Air-Pollution-Monitoring-system
docker compose up -d --build
curl http://localhost:8080/readyz     # {"status":"ready",...} within ~30s
```

Open http://localhost:8081 for the dashboard. A simulated device
(`sim-001`) starts publishing automatically -- no hardware required. Full
walkthrough, ports, and per-service dev setup:
[docs/local-development.md](docs/local-development.md).

## Tests

```bash
cd device-agent && .venv/Scripts/python -m pytest -v        # 21 passed
cd ingestion-service && .venv/Scripts/python -m pytest -v   # 10 passed
docker build --target test -f processing-api/Dockerfile .   # 15 passed (no local .NET SDK needed)
cd dashboard && npm run test                                 # 13 passed
```

Details, coverage, and what each suite actually exercises:
[docs/testing.md](docs/testing.md).

## Documentation

[architecture](docs/architecture.md) - [API reference](docs/api.md) +
[OpenAPI spec](docs/openapi/processing-api.json) -
[data model](docs/data-model.md) - [MQTT topics](docs/mqtt-topics.md) -
[device protocol](docs/device-protocol.md) -
[sensor calibration & limitations](docs/calibration.md) -
[hardware BOM](docs/hardware-bom.md) - [security](docs/security.md) -
[observability](docs/observability.md) - [runbook](docs/runbook.md) -
[troubleshooting](docs/troubleshooting.md) -
[local development](docs/local-development.md) -
[deployment](docs/deployment.md) -
[environment variables](docs/environment-variables.md) -
[account activation checklist](docs/account-activation-checklist.md) -
[ADRs](docs/adr/)

## Known limitations

- **No authentication** on the REST API or SignalR hub -- a deliberate
  scope decision for a demo with no sensitive data (ambient sensor readings
  only); do not deploy publicly without adding it. See
  [docs/security.md](docs/security.md).
- **`air_quality_index_raw` is not a calibrated CO2 reading** -- it's an
  uncalibrated MQ-135 proxy. `co_ppm` is a datasheet-curve-fit estimate, not
  a lab-calibrated measurement. See [docs/calibration.md](docs/calibration.md).
- **No alert deduplication** -- a sustained threshold breach raises a new
  alert on every reading rather than one open alert that resolves. Visible
  in the screenshot above. See [docs/runbook.md](docs/runbook.md).
- **AWS IoT Core mutual-TLS client certificate wiring** is documented but
  not implemented/tested against a real endpoint. See
  [docs/account-activation-checklist.md](docs/account-activation-checklist.md).

## Deployment

This project runs entirely locally by default. Production wiring (Terraform
modules, environment-variable contract, IAM policies) already exists in
code; only account creation and `terraform apply` remain. See
[docs/deployment.md](docs/deployment.md) and
[docs/account-activation-checklist.md](docs/account-activation-checklist.md).

## License

MIT -- see [LICENSE](LICENSE). Third-party dependencies and their licenses:
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Contact

satyam.patel8294@gmail.com
