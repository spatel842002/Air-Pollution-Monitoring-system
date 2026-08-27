# Data model

## DynamoDB: `device_readings`

Current *and* recent state live in one table -- there is no separate
"current state" table to keep in sync.

| Attribute | Type | Role |
|---|---|---|
| `device_id` | S | Partition key |
| `timestamp` | S (ISO-8601) | Sort key |
| `sequence` | N | Device's monotonic per-message counter |
| `source` | S | `"hardware"` or `"simulator"` |
| `co_ppm`, `air_quality_index_raw`, `rs_ro_ratio_co`, `rs_ro_ratio_air_quality` | N | See [docs/calibration.md](calibration.md) |

Access patterns:

- **Latest reading for a device**: `Query` with `ScanIndexForward=false, Limit=1`.
- **Recent history for a device**: same `Query`, `Limit=N` (default 100, capped
  at 1000 by the API).
- **List every known device** (`GET /api/devices`): a table `Scan` projecting
  only `device_id`, deduplicated in memory (`DynamoDbDeviceReadingsStore.ListKnownDeviceIdsAsync`).
  **This is the one deliberately-not-production-scale piece of this schema**:
  fine for a handful of devices, but a Scan over a large table doesn't scale.
  A real fleet would add a GSI with a small, bounded number of partition
  values (e.g. one per region or a constant `"ALL_DEVICES"` shard key with
  write-sharding) so device listing is a `Query`, not a `Scan`.

## DynamoDB: `device_alerts`

| Attribute | Type | Role |
|---|---|---|
| `device_id` | S | Partition key |
| `raised_at_alert_id` | S (`{raised_at ISO-8601}#{alert_id}`) | Sort key |
| `alert_id`, `severity`, `rule`, `metric`, `value`, `threshold` | S/N | See `contracts/schemas/alert.schema.json` |

Access patterns:

- **Alerts for one device**: `Query`, `ScanIndexForward=false, Limit=N`.
- **Alerts across all devices** (`GET /api/alerts`): a table `Scan`, same
  scaling caveat as device listing above -- see
  `DynamoDbDeviceAlertsStore.ListRecentAlertsAsync`. Production fix is the
  same GSI-on-a-bucketed-key approach (e.g. one partition per UTC day).

## S3 / MinIO: historical batches

Key layout: `historical/{device_id}/{yyyy-MM-dd}/{flushed_at}.ndjson`

Each object is newline-delimited JSON, one line per `TelemetryMessage`,
written by `HistoricalBatchFlushService` on a timer
(`HISTORICAL_BATCH_FLUSH_SECONDS`, default 60s) or when the in-memory buffer
is drained. Partitioning by device and date is what makes a lifecycle rule
(expire after N days) or a bulk reprocessing job practical without scanning
every object.

## Redis

Two pub/sub channels, no persisted state:

- `apms:telemetry` -- every processed reading, relayed to SignalR clients
  subscribed to that device's group.
- `apms:alerts` -- every raised alert, same relay pattern.

Redis is also the SignalR scale-out backplane
(`Microsoft.AspNetCore.SignalR.StackExchangeRedis`), so a browser connected to
one `processing-api` instance still receives pushes produced by another
instance.

## SQS: `telemetry` + `telemetry-dlq`

Standard queue (not FIFO -- ordering across devices doesn't matter, and
within a device, `sequence` in the message body is what establishes order for
anything that cares). Redrive policy sends a message to `telemetry-dlq` after
`TELEMETRY_DLQ_MAX_RECEIVE_COUNT` (default 5) failed processing attempts --
see `scripts/bootstrap_local_infra.py` for the local provisioning and
`infra/terraform` for the production equivalent.
