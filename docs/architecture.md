# Architecture

## System overview

```mermaid
flowchart LR
    subgraph Device["Device (real Pi or simulator)"]
        agent["device-agent\n(Python)"]
    end

    subgraph Broker["Mosquitto (dev) / AWS IoT Core (prod)"]
        mqtt[("MQTT broker")]
    end

    subgraph Buffer["ingestion-service (Python)"]
        bridge["MQTT -> SQS bridge\nvalidate + dedup"]
    end

    subgraph Queue["SQS-compatible queue"]
        sqs[("telemetry queue + DLQ")]
    end

    subgraph Api["processing-api (.NET 10)"]
        worker["TelemetryConsumerWorker"]
        processor["TelemetryProcessor\n(transform + alert rules)"]
        rest["REST API"]
        hub["SignalR hub"]
    end

    subgraph Stores["Storage"]
        ddb[("DynamoDB\ncurrent + recent state")]
        s3[("S3 / MinIO\nhistorical batches")]
        redis[("Redis\npub/sub + SignalR backplane")]
    end

    dash["dashboard (React)"]

    agent -- "telemetry topic" --> mqtt
    mqtt -- "commands topic" --> agent
    mqtt -- "telemetry topic" --> bridge
    bridge -- "SendMessage" --> sqs
    sqs -- "long poll" --> worker
    worker --> processor
    processor -- "save reading" --> ddb
    processor -- "batch flush" --> s3
    processor -- "alert" --> mqtt
    processor -- "publish" --> redis
    redis -- "relay" --> hub
    hub -- "WebSocket" --> dash
    rest -- "REST" --> dash
    dash -- "poll + live updates" --> rest
```

## Components

| Component | Language/stack | Responsibility |
|---|---|---|
| `device-agent` | Python | Reads MQ-7/MQ-135 via ADS1115 (or simulates the same contract), publishes telemetry, reacts to start/stop/interval commands |
| Mosquitto | Eclipse Mosquitto (Docker) | Local free MQTT broker. Production uses AWS IoT Core over the same topic taxonomy -- see [docs/mqtt-topics.md](mqtt-topics.md) and `infra/terraform` |
| `ingestion-service` | Python | Subscribes to `devices/+/telemetry`, validates against the JSON Schema contract, deduplicates redeliveries, forwards to SQS |
| SQS queue + DLQ | LocalStack (dev) / AWS SQS (prod) | Durable buffer between ingestion and processing, with a redrive policy to a dead-letter queue |
| `processing-api` | C# / ASP.NET Core 10 | Consumes the queue, transforms readings, evaluates alert thresholds, persists to DynamoDB + S3, publishes alerts (MQTT + Redis), serves the REST API and a SignalR hub |
| DynamoDB | DynamoDB Local (dev) / AWS DynamoDB (prod) | Current + recent per-device state, keyed on `(device_id, timestamp)` |
| S3 / MinIO | MinIO (dev) / AWS S3 (prod) | Batched historical telemetry, partitioned by device and date |
| Redis | Redis container | Pub/sub fan-out for live dashboard updates and the SignalR scale-out backplane |
| `dashboard` | React + TypeScript + Vite | Device list, live chart, alert banner, history table |

## Why this shape

- **Shared contract, two producers.** `device-agent` runs identically in `--mode hardware` or `--mode simulate`; both paths validate against the same `contracts/schemas/*.json` before publishing, so the simulator is not a separate, drifting code path (see [docs/device-protocol.md](device-protocol.md)).
- **MQTT -> SQS bridge, not a direct SQS-writing device.** Real embedded devices in this domain (Raspberry Pi behind AWS IoT Core) publish over MQTT; the bridge is what turns that into a durable, retryable queue with a DLQ, and is the same shape a production AWS IoT Core topic rule would produce.
- **DynamoDB for hot state, S3 for cold history.** Query patterns are "give me this device's latest/last-N readings" (DynamoDB Query, sorted by range key) and "give me a bulk historical export" (S3 batch objects) -- two different access patterns, two different stores, rather than forcing both through one.
- **Redis pub/sub, not direct SignalR-from-worker.** `processing-api` can run as more than one instance; publishing to Redis and relaying through every instance's own `RedisBridgeService` is what makes "any instance can push to any connected browser" true instead of aspirational.

## Known limitations (by design, for this project's scale)

- `IDeviceReadingsStore.ListKnownDeviceIdsAsync` and the alerts-listing endpoint use a DynamoDB `Scan`. Fine for a handful of devices; a real fleet would need a GSI on a bucketed partition key. See [docs/data-model.md](data-model.md).
- The MQTT broker runs with `allow_anonymous true` in local dev only -- see [docs/security.md](security.md) for the production AWS IoT Core certificate-based model.
