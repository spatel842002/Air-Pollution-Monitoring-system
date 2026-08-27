# ADR-0004: Redis pub/sub + SignalR backplane for live dashboard updates

## Status

Accepted

## Context

The dashboard needs near-real-time updates when new telemetry/alerts arrive,
without hammering the REST API with tight polling, and needs to keep working
correctly if `processing-api` runs as more than one replica.

## Decision

`processing-api` publishes every processed reading and every raised alert to
two Redis pub/sub channels (`TelemetryLivePublisher`, `RedisAlertPublisher`).
Every `processing-api` instance runs a `RedisBridgeService` that subscribes
to both channels and relays messages to its own connected SignalR clients,
grouped by `device_id`. SignalR itself uses
`Microsoft.AspNetCore.SignalR.StackExchangeRedis` as its scale-out backplane.

## Consequences

- A message published because of a reading processed by *instance A* reaches
  a browser connected to *instance B*, because both instances relay from the
  same Redis channels. This is what makes "processing-api scales
  horizontally" true for the live-update path, not just the queue-consuming
  path (see [docs/runbook.md](../runbook.md)'s scaling note).
- Two independent Redis mechanisms are in play (the app-level pub/sub
  channels, and SignalR's own separate backplane connection) -- this looked
  redundant at first glance but they solve different problems: the pub/sub
  channels are how *my* code learns "a new reading/alert exists" across
  instances, while the SignalR backplane is how *SignalR itself* fans a
  `Clients.Group(...).SendAsync(...)` call out to every instance's
  WebSocket connections. Removing either breaks scale-out for that half of
  the pipeline.
- The dashboard still polls the REST API on an interval (`useEffect` +
  `setInterval` in `Dashboard.tsx`) as a baseline/fallback, and layers live
  pushes on top via `useLiveUpdates`. This was a deliberate choice for
  resilience: if the SignalR connection is down, the UI still shows data
  that's at most one poll interval stale rather than nothing.
