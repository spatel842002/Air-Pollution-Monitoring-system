# ADR-0002: One DynamoDB table for current + recent state

## Status

Accepted

## Context

The dashboard needs both "the latest reading for device X" and "the last N
readings for device X". A common pattern is a separate "current state" table
(one item per device, overwritten on every update) plus a separate history
table, so "latest" is an O(1) `GetItem` instead of a `Query`.

## Decision

Use one table (`device_readings`, `PK=device_id`, `SK=timestamp`) for both.
"Latest" is `Query(ScanIndexForward=false, Limit=1)`; "recent" is the same
`Query` with a larger `Limit`.

## Consequences

- No second table to keep in sync -- a write always has one destination, so
  there's no possibility of "current" and "history" disagreeing.
- "Latest" costs a `Query` instead of a `GetItem` -- negligibly more
  expensive at this project's scale (DynamoDB Query by partition key with a
  small limit is still a single-digit-millisecond operation), and not worth
  the added write-path complexity of maintaining a second table for a
  portfolio-scale system.
- `ListKnownDeviceIdsAsync` (device listing) has to `Scan` this table rather
  than reading a small dedicated registry -- an explicit, documented
  trade-off (see [docs/data-model.md](../data-model.md)), not an oversight.
  Revisit if device count grows beyond what a demo needs.
