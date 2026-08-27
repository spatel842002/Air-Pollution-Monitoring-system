# AGENTS.md

Instructions for any AI coding agent working in this repository.

## What this project is

A local-first, cloud-shaped air-quality telemetry pipeline: a Python
device-agent (real ADS1115/MQ-7/MQ-135 hardware or a hardware-free
simulator, identical code path either way) publishes over MQTT; a Python
ingestion-service bridges to an SQS-compatible queue; a .NET 10
processing-api consumes, persists, evaluates alerts, and serves a REST API +
SignalR hub; a React dashboard visualizes it. Everything runs free/local via
`docker compose up -d --build` -- no AWS/hosted account needed for
development.

## Truthfulness constraints (non-negotiable)

- **`air_quality_index_raw` is never CO2 ppm or any other certified gas
  measurement.** It is an uncalibrated MQ-135 proxy. See
  [docs/calibration.md](docs/calibration.md). Do not add code or docs that
  imply otherwise.
- **`co_ppm` is an estimate**, not a certified CO measurement -- datasheet
  curve fit, not lab calibration.
- Don't claim a feature, test, or integration works without having actually
  run it. This project's docs (especially
  [docs/troubleshooting.md](docs/troubleshooting.md) and
  [docs/runbook.md](docs/runbook.md)) intentionally describe real bugs hit
  during development (a DI startup deadlock, a MinIO credential mismatch, an
  alert-repetition limitation) rather than glossing over them. Keep that
  standard.
- Don't remove or soften a documented limitation to make the project look
  more finished than it is.

## Architecture boundaries

- `contracts/schemas/*.json` is the single source of truth for message
  shapes. `device-agent` and `ingestion-service` validate against these
  files directly (via `CONTRACTS_DIR`/directory-walk-up); `processing-api`'s
  C# records in `Contracts/*.cs` are hand-kept in sync with them (there is
  no cross-language codegen) -- if you change a schema, update the C#
  records in the same change.
- Don't add a new AWS/Azure SDK call without an env-var-driven endpoint
  override (`*_ENDPOINT_URL`) so local dev keeps working against
  LocalStack/DynamoDB Local/MinIO -- see
  [docs/environment-variables.md](docs/environment-variables.md).
- Don't register a type as both `TInterface` and a factory that resolves
  `IEnumerable<TInterface>`/`GetServices<TInterface>()` in
  `processing-api`'s DI container -- this caused a real infinite-recursion
  startup hang once (see
  [docs/troubleshooting.md](docs/troubleshooting.md)).

## Release gate (run before considering any change done)

```bash
# device-agent
cd device-agent && .venv/Scripts/python -m ruff check . && .venv/Scripts/python -m black --check . \
  && .venv/Scripts/python -m mypy src && .venv/Scripts/python -m pytest -v

# ingestion-service
cd ingestion-service && .venv/Scripts/python -m ruff check . && .venv/Scripts/python -m black --check . \
  && .venv/Scripts/python -m mypy src && .venv/Scripts/python -m pytest -v -m "not integration"

# processing-api (no local .NET SDK required -- runs in the containerized SDK)
docker build --target test -f processing-api/Dockerfile -t apms-processing-api-test .

# dashboard
cd dashboard && npm run lint && npm run test && npm run build

# infra
MSYS_NO_PATHCONV=1 docker run --rm -v "$(pwd)/infra/terraform:/workspace" -w /workspace hashicorp/terraform:1.13 fmt -check
MSYS_NO_PATHCONV=1 docker run --rm -v "$(pwd)/infra/terraform:/workspace" -w /workspace hashicorp/terraform:1.13 validate

# full stack smoke test
docker compose up -d --build
curl -sf http://localhost:8080/readyz
```

See [docs/testing.md](docs/testing.md) for what each gate covers and current
pass counts.

## Repo-specific gotchas

- No local .NET SDK or Terraform CLI is assumed -- every gate command above
  runs via Docker. Don't add a step that requires a local install of either
  without also documenting the Docker-based equivalent.
- MinIO validates credentials against its own `MINIO_ROOT_USER`/`PASSWORD`,
  not the `test`/`test` dummy credentials LocalStack/DynamoDB Local accept --
  `S3_ACCESS_KEY_ID`/`S3_SECRET_ACCESS_KEY` are intentionally separate from
  `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY`.
- `localstack/localstack` must stay pinned to a Community-licensed version
  (currently `4.6.0`) -- newer "year"-versioned tags require a free
  LocalStack account token even for SQS.
