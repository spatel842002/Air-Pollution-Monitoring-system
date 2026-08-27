# Local development

## Prerequisites

- Docker Desktop (or another Docker Engine + Compose v2)
- For editing individual services outside Docker: Python 3.11+
  (`device-agent`, `ingestion-service`), .NET 10 SDK (`processing-api`, or
  just use `docker build --target test` -- see
  [docs/troubleshooting.md](troubleshooting.md)), Node.js 22+ (`dashboard`)

Nothing else. No AWS/Azure account, no paid service of any kind.

## One-command bring-up

```bash
git clone https://github.com/spatel842002/Air-Pollution-Monitoring-system.git
cd Air-Pollution-Monitoring-system
cp .env.example .env   # optional -- docker-compose.yml has working defaults without it
docker compose up -d --build
```

This starts, in dependency order: Mosquitto, LocalStack (SQS), DynamoDB
Local, MinIO, Redis, the OTel Collector, Prometheus, Grafana; a one-shot
`bootstrap` job that provisions the SQS queue+DLQ, DynamoDB tables, and MinIO
bucket; then `ingestion-service`, `processing-api`, `device-agent-sim`
(a simulated device publishing every 5s), and the `dashboard`.

## Where things run

| Thing | URL |
|---|---|
| Dashboard | http://localhost:8081 |
| processing-api REST + Swagger (dev mode only) | http://localhost:8080 |
| Grafana | http://localhost:3001 (anonymous viewer) |
| Prometheus | http://localhost:9090 |
| MinIO console | http://localhost:9001 (`minioadmin`/`minioadmin`) |
| Mosquitto | `localhost:1883` (any MQTT client) |

## Verifying it's actually working

```bash
curl http://localhost:8080/readyz          # {"status":"ready",...}
curl http://localhost:8080/api/devices     # should show sim-001 within ~10s
```

Or just open http://localhost:8081 and watch the chart move.

## Working on one service at a time

Each service has its own dependency manifest and can be developed with the
rest of the stack running in Docker:

```bash
# device-agent, pointed at the dockerized broker
cd device-agent
python -m venv .venv && .venv/Scripts/pip install -e . -r requirements-dev.txt
DEVICE_ID=dev-001 MQTT_HOST=localhost .venv/Scripts/device-agent --mode simulate

# processing-api, pointed at the dockerized infra (needs .NET SDK, or use
# `docker compose up -d --build processing-api` to rebuild just that image)
cd processing-api
TELEMETRY_QUEUE_URL=http://localhost:4566/000000000000/telemetry \
SQS_ENDPOINT_URL=http://localhost:4566 AWS_ACCESS_KEY_ID=test AWS_SECRET_ACCESS_KEY=test \
DYNAMODB_ENDPOINT_URL=http://localhost:8000 \
S3_ENDPOINT_URL=http://localhost:9000 S3_FORCE_PATH_STYLE=true S3_ACCESS_KEY_ID=minioadmin S3_SECRET_ACCESS_KEY=minioadmin \
REDIS_URL=localhost:6379 MQTT_HOST=localhost \
dotnet run --project src/ProcessingApi

# dashboard, against the dockerized processing-api
cd dashboard
npm install
VITE_API_BASE_URL=http://localhost:8080/api VITE_HUB_URL=http://localhost:8080/hubs/live-updates npm run dev
```

## Resetting local state

```bash
docker compose down -v
docker compose up -d --build
```

## Simulating multiple devices

```bash
SIM_DEVICE_ID=sim-002 docker compose run -d --name apms-sim-002 device-agent-sim
```

(`docker compose run` reuses the `device-agent-sim` service definition with
a different `SIM_DEVICE_ID` without editing `docker-compose.yml`.)
