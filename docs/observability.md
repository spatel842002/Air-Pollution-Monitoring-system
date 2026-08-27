# Observability

## Metrics

`processing-api` exposes two metrics surfaces simultaneously:

- **`GET /metrics`** -- Prometheus-format scrape endpoint
  (`OpenTelemetry.Exporter.Prometheus.AspNetCore`, wired via
  `UseOpenTelemetryPrometheusScrapingEndpoint()` in `Program.cs`). Scraped by
  the local Prometheus container every 15s (`infra/prometheus/prometheus.yml`).
- **OTLP export** -- traces and metrics are also pushed to
  `OTEL_EXPORTER_OTLP_ENDPOINT` (the local `otel-collector`, which re-exports
  metrics to its own Prometheus-format endpoint on `:8889` and logs traces via
  its `debug` exporter). This is the same shape a hosted backend (Datadog,
  Azure Monitor/Application Insights, Grafana Cloud) would receive -- swap the
  endpoint and add the backend's auth headers, nothing else changes.

The provisioned Grafana dashboard
(`infra/grafana/provisioning/dashboards/json/processing-api-overview.json`)
graphs what ASP.NET Core's built-in OpenTelemetry instrumentation actually
emits: HTTP request rate and p95 duration by route, and target up/down. It
does not fabricate panels for metrics this build doesn't emit (there is no
custom `alerts_raised_total` counter yet, for example -- see
[docs/troubleshooting.md](troubleshooting.md) if you add one and need to wire
it into the dashboard).

## Logs

Structured console logging via the default ASP.NET Core / Python `logging`
setup. Every log line that matters operationally includes the fields needed
to search on it:

- `device_id`, `sequence` on telemetry-path logs
- `alert_id`, `rule`, `severity` on alert logs
- SQS `message_id` on queue-consumer logs

There is no centralized log aggregator wired up locally (that's a hosted-only
concern -- see [docs/account-activation-checklist.md](account-activation-checklist.md));
`docker compose logs -f <service>` is the local equivalent.

## Traces

OTLP traces cover incoming HTTP requests (`AddAspNetCoreInstrumentation`) and
outgoing HTTP calls (`AddHttpClientInstrumentation`) in `processing-api`.
There is no trace context propagation across the MQTT -> SQS -> processing-api
hop yet (MQTT and SQS message attributes aren't carrying a trace ID) -- a
request into `processing-api`'s REST API is fully traced; a telemetry
message's journey from `device-agent` through `ingestion-service` is only
visible through correlated timestamps and `device_id`/`sequence`, not a single
trace ID. This is a known, documented gap, not a hidden one.

## Health and readiness

| Endpoint | Checks | Use |
|---|---|---|
| `GET /healthz` | Process is up, nothing else | Liveness probe |
| `GET /readyz` | DynamoDB `DescribeTable`, SQS `GetQueueAttributes`, Redis `PING`, each with a 3s timeout | Readiness probe -- 503 with per-dependency detail if anything is down |

See `ProcessingApi/Api/HealthEndpoints.cs`.

## Local dashboards

| Tool | URL (docker-compose default ports) |
|---|---|
| Grafana | http://localhost:3001 (anonymous viewer access enabled locally) |
| Prometheus | http://localhost:9090 |
| MinIO console | http://localhost:9001 |
