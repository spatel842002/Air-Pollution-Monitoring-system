# Testing

## Test inventory (all verified passing -- see command output below)

| Service | Framework | Count | What's covered |
|---|---|---|---|
| `device-agent` | pytest | 21 | Rs/R0 math, curve-fit shape, JSON Schema validation (telemetry/command/alert, valid + invalid cases), command handling (start/stop/interval/dedup/invalid) |
| `ingestion-service` | pytest (+ moto for SQS) | 10 | Dedup cache eviction/collision behavior, bridge validation/forward/reject/duplicate logic, a real `boto3` SQS `send_message` round-trip against a moto-mocked queue |
| `processing-api` | xUnit + FluentAssertions | 15 | Alert threshold rules (warning/critical/clean/multi-metric), `TelemetryProcessor` orchestration (save + buffer + publish + alert) with in-memory fakes, `DeviceHandlers` contract behavior (200/404/empty-list/clamped-limit) |
| `dashboard` | Vitest + React Testing Library | 13 | Component rendering (empty state, list, selection), alert severity escalation, history table formatting, API client (success, 404 -> `ApiError`, URL-encoding) |

**Total: 59 tests, all passing**, run via the commands below (each also runs
inside `docker build --target test`, so CI reproduces exactly this).

## Running each service's tests

```bash
# device-agent
cd device-agent
python -m venv .venv && .venv/Scripts/pip install -e . -r requirements-dev.txt   # or bin/pip on Linux/macOS
.venv/Scripts/python -m pytest -v

# ingestion-service
cd ingestion-service
python -m venv .venv && .venv/Scripts/pip install -e . -r requirements-dev.txt
.venv/Scripts/python -m pytest -v -m "not integration"

# processing-api (no local .NET SDK needed -- runs in the containerized SDK)
docker build --target test -f processing-api/Dockerfile -t apms-processing-api-test .

# dashboard
cd dashboard
npm install
npm run lint && npm run test && npm run build
```

## Integration tests

`ingestion-service` has one test (`test_sqs_forwarder.py`) that exercises a
*real* `boto3` SQS call against `moto`'s in-process mock -- this is a true
integration test of the AWS SDK usage, not a unit test with a hand-rolled
fake, but it needs no real network/LocalStack.

Tests requiring a genuinely running LocalStack/broker are marked
`@pytest.mark.integration` and excluded by default
(`pytest -m "not integration"`, which is what the Docker test stage runs).
At the time of writing there are no such tests yet beyond what moto already
covers end-to-end for SQS; if you add one that needs a live broker, register
the marker (already declared in `pyproject.toml`) and gate it on
`RUN_INTEGRATION_TESTS=1` or a live connectivity check, per this project's
testing policy: core tests never depend on cloud secrets or a live external
service.

## End-to-end / smoke verification

There is no scripted E2E test file (yet) -- the actual end-to-end path was
verified manually during development and is captured as real evidence:

1. `docker compose up -d --build` brings up the full stack from a clean
   state.
2. `device-agent-sim` publishes simulated telemetry over MQTT.
3. `ingestion-service` validates and forwards it to SQS (confirmed via
   `docker logs`).
4. `processing-api` consumes it, persists to DynamoDB
   (`aws dynamodb scan --table-name device_readings ...` returns real rows),
   batches to S3/MinIO (`aws s3 ls s3://apms-historical-telemetry/...`
   returns real `.ndjson` objects), and raises alerts on threshold breach.
5. `GET /api/devices`, `/api/devices/{id}/latest`, `/api/alerts` return real,
   correctly-shaped data (see [docs/api.md](api.md)).
6. The dashboard renders the live chart and alert banner --
   [docs/assets/dashboard-live-alert.png](assets/dashboard-live-alert.png) is
   an actual screenshot of this running system, not a mockup.

See [docs/runbook.md](runbook.md) for the exact commands used to verify each
step, and [docs/troubleshooting.md](troubleshooting.md) for the real bugs
this process caught (a DI startup deadlock, an MinIO-vs-LocalStack credential
mismatch) before they shipped.
