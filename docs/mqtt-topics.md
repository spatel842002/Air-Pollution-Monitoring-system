# MQTT topic taxonomy

Every device has three, always-separate topics. Nothing else publishes or
subscribes to `devices/{device_id}/telemetry` except the device (publish) and
`ingestion-service` (subscribe); nothing else touches `.../commands` except an
operator/API (publish) and the device (subscribe); nothing else touches
`.../alerts` except `processing-api` (publish) and any observer, including the
device itself if it wants to react to its own alerts (subscribe).

| Topic | Publisher | Subscriber(s) | Payload schema |
|---|---|---|---|
| `devices/{device_id}/telemetry` | device-agent (hardware or simulator) | ingestion-service | `contracts/schemas/telemetry.schema.json` |
| `devices/{device_id}/commands` | operator / a future admin API | device-agent | `contracts/schemas/command.schema.json` |
| `devices/{device_id}/alerts` | processing-api | any dashboard/observer | `contracts/schemas/alert.schema.json` |

`device_id` matches `^[a-zA-Z0-9_-]{3,64}$` (see the telemetry schema) and must
never be a MAC address, serial number, or anything else that could identify a
physical deployment location.

## QoS and delivery semantics

- All publishes use **QoS 1** (at-least-once). Every consumer is written to
  tolerate redelivery:
  - `device-agent` dedups commands by `command_id` (see `agent.py`'s
    `_last_command_id` check) -- only an *immediate* repeat is dropped, which
    is sufficient for QoS 1 redelivery of the message just received.
  - `ingestion-service` dedups telemetry by `(device_id, sequence)` in
    `SeenMessageCache` before forwarding to SQS.
- Retained messages are **not** used. A newly-subscribed dashboard/observer
  gets state through the REST API's `/latest` endpoint, not through MQTT
  retention.

## Local vs. production broker

Locally, `docker-compose.yml` runs Eclipse Mosquitto with anonymous access on
a private Docker network (`infra/mosquitto/mosquitto.conf`) -- acceptable
only because it is not reachable from outside the compose network. Production
uses AWS IoT Core with per-device X.509 certificates and an IoT policy scoped
to that device's own three topics; see [docs/security.md](security.md) and
`infra/terraform` for the certificate/policy shape.
