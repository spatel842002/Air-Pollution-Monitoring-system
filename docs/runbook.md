# Runbook

## Starting the stack

```bash
docker compose up -d --build
```

Bring-up order (enforced by `depends_on` conditions in `docker-compose.yml`):
infra containers (mosquitto, localstack, dynamodb-local, minio, redis) become
healthy -> the one-shot `bootstrap` service provisions the SQS queue/DLQ,
DynamoDB tables, and S3 bucket and exits 0 -> `ingestion-service`,
`processing-api`, `device-agent-sim` start -> `dashboard` starts.

Verify: `curl http://localhost:8080/readyz` should return
`{"status":"ready",...}` within ~30s of `processing-api` starting.

## Alert thresholds

Defaults (`ALERT_CO_PPM_WARNING=9`, `ALERT_CO_PPM_CRITICAL=35`,
`ALERT_AIR_QUALITY_WARNING=200`, `ALERT_AIR_QUALITY_CRITICAL=400`) are chosen
to be low enough that the simulator's occasional spikes
(`SimulatedVoltageSource`, ~3% chance per reading per channel) visibly
trigger both severities during a short local demo -- they are **demo
thresholds, not a safety standard**. Retune via the `ALERT_*` environment
variables (see [docs/environment-variables.md](environment-variables.md))
for anything beyond a demo.

## Known limitation: no alert deduplication/hysteresis

`AlertEvaluator` re-evaluates thresholds on every reading. A device that
stays above a threshold for a sustained period raises a *new* alert record
on every single reading during that period (visible directly in the
dashboard's alert banner during a real run -- see
`docs/assets/dashboard-live-alert.png`). This is intentional simplicity for
this build's scope, not a bug: there is no alert lifecycle (open -> resolved),
no per-rule cooldown, and no "only alert on a state transition" logic. A
production system would add a cooldown window or hysteresis (e.g., don't
re-raise the same `(device_id, rule)` alert within N minutes, and add a
`resolved_at` transition when the metric drops back below threshold --
`DeviceAlert.ResolvedAt` already exists in the schema for this, it's just
never set anywhere yet).

## Common failure scenarios

| Symptom | Likely cause | Fix |
|---|---|---|
| `processing-api` container runs but never logs "Now listening" and doesn't respond to any HTTP request | A singleton-lifetime hosted service's DI graph has a cycle or a captive scoped dependency, blocking host startup before Kestrel binds | `docker logs <container>` while it's hanging; if nothing is printed past a partial startup log, add temporary `Console.WriteLine` markers around `builder.Build()`/`app.Run()` and each `AddHostedService` registration's constructor to bisect. (This exact bug happened during this project's own build -- see `docs/troubleshooting.md`.) |
| `HistoricalBatchFlushService` logs `AmazonS3Exception: The Access Key Id you provided does not exist` | `S3_ACCESS_KEY_ID`/`S3_SECRET_ACCESS_KEY` not set separately from `AWS_ACCESS_KEY_ID` -- MinIO validates against its own root user, not LocalStack's dummy credentials | Set `S3_ACCESS_KEY_ID`/`S3_SECRET_ACCESS_KEY` to `MINIO_ROOT_USER`/`MINIO_ROOT_PASSWORD` (docker-compose.yml already does this) |
| `bootstrap` service fails with a LocalStack license/auth error | Using a LocalStack image version (2025.x+ "year" versioning) that requires `LOCALSTACK_AUTH_TOKEN` even for SQS | Pin `localstack/localstack` to a Community-licensed version (`docker-compose.yml` uses `4.6.0`) |
| Dashboard shows "Could not reach the API" | `processing-api` not ready yet, or not running | `docker compose ps`, `curl http://localhost:8080/healthz` |
| No telemetry appears for a device | `device-agent-sim` not running, or MQTT connectivity broken | `docker compose logs device-agent-sim mosquitto ingestion-service` |

## Resetting to a clean state

```bash
docker compose down -v   # removes containers AND local infra volumes/state
docker compose up -d --build
```

## Scaling processing-api horizontally

`processing-api` is safe to run as more than one replica: SQS consumption is
naturally load-balanced across consumers, DynamoDB/S3 writes are idempotent
per-reading (same `device_id`+`timestamp` key), and SignalR's Redis
backplane means a browser connected to any instance receives updates
produced by any other instance. `docker compose up -d --scale processing-api=2`
demonstrates this locally (drop the fixed host port mapping first, or map to
different host ports, since two containers can't both bind `8080:8080`).
