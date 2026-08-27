"""ingestion-service: subscribes to MQTT device telemetry, validates it against
the shared contract, deduplicates redelivered messages, and forwards it to an
SQS-compatible queue for buffered downstream processing."""
