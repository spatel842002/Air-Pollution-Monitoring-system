# ADR-0001: MQTT broker choice and topic taxonomy

## Status

Accepted

## Context

Devices need to publish telemetry and receive commands over a
publish/subscribe transport. The project must run entirely free/local by
default, while production targets AWS IoT Core (matching the "Raspberry Pi +
AWS IoT Core/MQTT" framing this project is built around).

## Decision

Use Eclipse Mosquitto as the local broker (Docker container, anonymous auth,
private network only) and AWS IoT Core in production, connected to over the
same three-topic taxonomy: `devices/{id}/telemetry`, `devices/{id}/commands`,
`devices/{id}/alerts` (see [docs/mqtt-topics.md](../mqtt-topics.md)). No
application code differs between the two; only `MQTT_HOST`/`MQTT_PORT`/
`MQTT_TLS`/credentials change.

## Consequences

- `device-agent` and `ingestion-service` never need broker-specific code
  paths.
- AWS IoT Core's actual routing into the rest of the pipeline is done by an
  IoT topic rule (`infra/terraform/iot.tf`) that mirrors what
  `ingestion-service` does locally (subscribe -> forward to SQS) -- but
  that means in production, `ingestion-service` itself becomes redundant
  for the telemetry path specifically (IoT Core routes straight to SQS). It
  remains useful for local development (no IoT Core rule engine available
  locally) and could be kept in production purely as a validation/dedup
  layer in front of the rule-routed queue, or retired -- this project keeps
  it running in both environments for consistency and to avoid two
  divergent paths through the system.
- Mosquitto's local anonymous access is a known, documented limitation
  (see [docs/security.md](../security.md)), acceptable only because it never
  leaves the Docker network.
