# Environment variables

All variables below are read at startup and validated fail-fast (see
`device_agent/config.py`, `ingestion_service/config.py`,
`ProcessingApi/Options/ProcessingOptions.cs`) -- a missing required variable
produces an explicit error naming the variable, not a downstream crash.
`.env.example` at the repo root has these with safe local defaults;
docker-compose.yml also has inline defaults so `docker compose up` works with
no `.env` file at all.

## device-agent

| Variable | Required | Default | Notes |
|---|---|---|---|
| `DEVICE_ID` | yes | -- | `^[a-zA-Z0-9_-]{3,64}$`, never a MAC/serial |
| `MQTT_HOST` | no | `localhost` | |
| `MQTT_PORT` | no | `1883` | |
| `MQTT_USERNAME` / `MQTT_PASSWORD` | no | unset | |
| `MQTT_TLS` | no | `false` | |
| `PUBLISH_INTERVAL_SECONDS` | no | `5` | Overridable at runtime via a `set_publish_interval` command |
| `SENSOR_R0_CO_OHMS` / `SENSOR_R0_AIR_QUALITY_OHMS` | no | `10000` | **Calibration values, not safe defaults for real hardware** -- see [docs/calibration.md](calibration.md) |
| `SENSOR_V_SUPPLY_VOLTS` | no | `5` | |
| `SENSOR_R_LOAD_OHMS` | no | `10000` | |

## ingestion-service

| Variable | Required | Default | Notes |
|---|---|---|---|
| `MQTT_HOST` / `MQTT_PORT` / `MQTT_USERNAME` / `MQTT_PASSWORD` / `MQTT_TLS` | no | see above | |
| `AWS_REGION` | no | `us-east-1` | |
| `SQS_ENDPOINT_URL` | no | unset (real AWS) | Set to `http://localstack:4566` locally |
| `TELEMETRY_QUEUE_URL` | yes | -- | Full queue URL, from `scripts/bootstrap_local_infra.py` or Terraform output |
| `AWS_ACCESS_KEY_ID` / `AWS_SECRET_ACCESS_KEY` | no | unset (default credential chain) | `test`/`test` locally against LocalStack |

## processing-api

| Variable | Required | Default | Notes |
|---|---|---|---|
| `MQTT_HOST` / `MQTT_PORT` / `MQTT_USERNAME` / `MQTT_PASSWORD` / `MQTT_TLS` | no | see above | Used to publish alerts back to `devices/{id}/alerts` |
| `AWS_REGION`, `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` | no | see above | |
| `SQS_ENDPOINT_URL` | no | unset | |
| `TELEMETRY_QUEUE_URL` | yes | -- | |
| `SQS_POLL_WAIT_TIME_SECONDS` | no | `10` | Long-poll wait |
| `SQS_MAX_MESSAGES_PER_POLL` | no | `10` | |
| `DYNAMODB_ENDPOINT_URL` | no | unset (real AWS) | `http://dynamodb-local:8000` locally |
| `DYNAMODB_TABLE_READINGS` | no | `device_readings` | |
| `DYNAMODB_TABLE_ALERTS` | no | `device_alerts` | |
| `RECENT_READINGS_RETAINED` | no | `500` | |
| `S3_ENDPOINT_URL` | no | unset (real AWS) | `http://minio:9000` locally |
| `S3_FORCE_PATH_STYLE` | no | `false` | Must be `true` for MinIO |
| `S3_HISTORICAL_BUCKET` | yes | -- | |
| `S3_ACCESS_KEY_ID` / `S3_SECRET_ACCESS_KEY` | no | falls back to `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY` | **Separate from the AWS credentials above.** MinIO validates against its own `MINIO_ROOT_USER`/`MINIO_ROOT_PASSWORD`, not LocalStack's dummy `test`/`test` |
| `HISTORICAL_BATCH_FLUSH_SECONDS` | no | `60` | |
| `HISTORICAL_BATCH_MAX_ITEMS` | no | `200` | |
| `REDIS_URL` | yes | -- | StackExchange.Redis connection string, e.g. `redis:6379` |
| `ALERT_CO_PPM_WARNING` / `ALERT_CO_PPM_CRITICAL` | no | `9` / `35` | See [docs/runbook.md](runbook.md) |
| `ALERT_AIR_QUALITY_WARNING` / `ALERT_AIR_QUALITY_CRITICAL` | no | `200` / `400` | |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | no | unset | e.g. `http://otel-collector:4317` |

## dashboard (build-time, Vite)

| Variable | Required | Default | Notes |
|---|---|---|---|
| `VITE_API_BASE_URL` | no | `/api` | Same-origin by default; the nginx image proxies `/api` and `/hubs` to `processing-api` |
| `VITE_HUB_URL` | no | `/hubs/live-updates` | |

## Local infra

| Variable | Required | Default | Notes |
|---|---|---|---|
| `MINIO_ROOT_USER` / `MINIO_ROOT_PASSWORD` | no | `minioadmin` / `minioadmin` | Dev-only credentials |
| `GRAFANA_ADMIN_PASSWORD` | no | `admin` | Dev-only |
| `TELEMETRY_QUEUE_NAME` / `TELEMETRY_DLQ_NAME` | no | `telemetry` / `telemetry-dlq` | |
| `TELEMETRY_DLQ_MAX_RECEIVE_COUNT` | no | `5` | |

## Production (unset locally, required when deploying)

See [docs/account-activation-checklist.md](account-activation-checklist.md)
for the full list of hosted-service variables (real AWS credentials, AWS IoT
Core endpoint/certs, a managed Redis URL, etc.) that replace the local
defaults above.
