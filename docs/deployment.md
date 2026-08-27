# Deployment

This project runs entirely on free/local services by default. This document
describes the production wiring that already exists in code -- provider
adapters chosen by environment variables, not a second code path -- and what
remains purely account/infrastructure creation (tracked separately in
[docs/account-activation-checklist.md](account-activation-checklist.md)).

## What changes between local and production

Nothing in application code. Every AWS client (`processing-api`'s SQS,
DynamoDB, S3 clients; `ingestion-service`'s SQS client) is constructed with
an optional `ServiceURL` override (`SQS_ENDPOINT_URL`, `DYNAMODB_ENDPOINT_URL`,
`S3_ENDPOINT_URL`). Set locally to point at LocalStack/DynamoDB
Local/MinIO; **unset** in production and the AWS SDK talks to real AWS using
the default credential chain (IAM role, environment credentials, etc.) --
see [docs/environment-variables.md](environment-variables.md).

The MQTT broker is the one piece that changes shape, not just endpoint:
locally it's Mosquitto with anonymous auth; production is AWS IoT Core with
per-device X.509 certificates. Both speak the same topic taxonomy
([docs/mqtt-topics.md](mqtt-topics.md)) and the same message schemas
(`contracts/schemas/`), so `device-agent`/`ingestion-service`/`processing-api`
code doesn't change -- only `MQTT_HOST`/`MQTT_PORT`/`MQTT_TLS`/credentials
and the device's certificate.

## Infrastructure as code

`infra/terraform/` defines the AWS resources a production deployment needs:
an IoT Core topic rule (routing `devices/+/telemetry` to SQS, mirroring what
`ingestion-service` does locally), the SQS queue + DLQ with a redrive policy,
the DynamoDB tables, the S3 bucket, and least-privilege IAM roles/policies
for the worker.

**This project only runs `terraform fmt` and `terraform validate` -- it never
runs `terraform apply`.** No AWS resources have been provisioned; nothing in
this repository has incurred, or will incur, cost. See
[docs/account-activation-checklist.md](account-activation-checklist.md) for
what a real `apply` would need and cost.

## Container images

Each service has a Dockerfile with a `runtime` target producing a minimal
production image (`mcr.microsoft.com/dotnet/aspnet:10.0` for
`processing-api`, `python:3.11-slim` for the Python services, `nginx:alpine`
serving the dashboard's static build). All run as a non-root user (`appuser`,
uid 10001, or nginx's built-in unprivileged user).

## Suggested production shape

```
AWS IoT Core (device certs) --topic rule--> SQS + DLQ
                                                |
                                    processing-api (ECS/EKS, 2+ replicas)
                                                |
                          DynamoDB    S3    ElastiCache (Redis)
                                                |
                                    Application Load Balancer (TLS)
                                                |
                          dashboard (static build on S3+CloudFront,
                            or served by the same ALB)
```

`processing-api` is designed to scale horizontally (SQS load-balances
consumption naturally; SignalR's Redis backplane fans out live updates
across instances -- see [docs/architecture.md](architecture.md)).

## Observability in production

`OTEL_EXPORTER_OTLP_ENDPOINT` points at the local `otel-collector` by
default; in production, point it at a hosted OTLP endpoint (Datadog Agent,
Azure Monitor/Application Insights' OTLP ingestion, Grafana Cloud, etc.) --
no code change, just the endpoint and whatever auth header that backend
needs (add via `OTEL_EXPORTER_OTLP_HEADERS`).

## What is NOT included

- No CDN/edge configuration beyond noting where the dashboard's static build
  would live.
- No autoscaling policy definitions (left as account-specific tuning).
- No secrets-manager integration wired into code -- production secrets are
  still just environment variables, sourced from whatever secrets store the
  hosting platform provides (ECS task definition secrets, Kubernetes
  Secrets, etc.) rather than baked into an image.
