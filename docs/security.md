# Security

## Threat model summary

| Asset | Threat | Mitigation |
|---|---|---|
| MQTT broker | Unauthorized device/client publishing forged telemetry or commands | Local dev: private Docker network only, not internet-exposed. Production: AWS IoT Core, one X.509 certificate per device, IoT policy scoped to that device's own three topics only (`devices/{its-own-id}/*`) |
| Telemetry ingestion | Malformed/malicious payloads | JSON Schema validation at two independent points: `device-agent` before publish, `ingestion-service` before forwarding to SQS. Invalid messages are rejected and counted, never forwarded |
| SQS queue | A single poison message blocking the queue forever | Redrive policy to `telemetry-dlq` after `TELEMETRY_DLQ_MAX_RECEIVE_COUNT` (default 5) failed attempts -- see [docs/data-model.md](data-model.md) |
| processing-api credentials | Hardcoded secrets in source/images | None committed; all credentials are environment variables, validated at startup, `.env` is gitignored, `.env.example` has no real values |
| REST API | Unauthenticated access | This portfolio build has no auth on the read-only telemetry/alert endpoints (there is nothing sensitive in them -- ambient sensor readings, no PII). See "Known gap" below before using this beyond a demo |
| Dashboard <-> API | Data exposure over the network | Local dev is plaintext HTTP on a private network. Production deployment docs ([docs/deployment.md](deployment.md)) assume TLS termination at the load balancer/ingress |
| Object storage (S3/MinIO) | Public bucket exposure | Bucket is not configured public; see `infra/terraform` for the least-privilege IAM policy a production worker role would use |

## Known gap: no authentication on processing-api

There is no login, API key, or IoT-style mutual-TLS auth in front of the REST
API or the SignalR hub in this build. This is a deliberate scope decision for
a portfolio-scale demo where the data involved (ambient CO / air-quality
index readings, no PII, no location beyond an opaque `device_id`) does not
justify the added complexity here, but it is a real limitation, not an
oversight to gloss over: **do not deploy this publicly without adding
authentication** (an API key on the REST routes and hub connection, or
fronting it with an authenticating reverse proxy, would both work).

## Secrets handling

- No secrets are committed. `.gitignore` excludes `.env*` (except
  `.env.example`), `*.pem`, `*.key`, `*.crt`.
- Local dev credentials (`test`/`test` for LocalStack, `minioadmin` for MinIO,
  `admin` for Grafana) are intentionally trivial and only reachable on the
  compose network -- they are not meant to be secure, only to demonstrate the
  credential-injection pattern production would use.
- CI runs a secret scan (gitleaks) on every push -- see
  `.github/workflows/ci.yml`.

## AWS IoT Core certificate handling (production)

Device certificates and private keys are provisioned per-device at
enrollment time and are never checked into this repository or baked into a
device image. See [docs/account-activation-checklist.md](account-activation-checklist.md)
for the exact provisioning steps once an AWS account exists.

## Reporting a vulnerability

See [SECURITY.md](../SECURITY.md) at the repo root.
