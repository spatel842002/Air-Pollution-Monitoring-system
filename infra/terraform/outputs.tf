output "telemetry_queue_url" {
  description = "Set as TELEMETRY_QUEUE_URL for ingestion-service and processing-api."
  value       = aws_sqs_queue.telemetry.url
}

output "telemetry_dlq_url" {
  value = aws_sqs_queue.telemetry_dlq.url
}

output "dynamodb_table_readings" {
  description = "Set as DYNAMODB_TABLE_READINGS."
  value       = aws_dynamodb_table.device_readings.name
}

output "dynamodb_table_alerts" {
  description = "Set as DYNAMODB_TABLE_ALERTS."
  value       = aws_dynamodb_table.device_alerts.name
}

output "s3_historical_bucket" {
  description = "Set as S3_HISTORICAL_BUCKET."
  value       = aws_s3_bucket.historical_telemetry.bucket
}

output "iot_data_ats_endpoint" {
  description = "Set as MQTT_HOST (without the port) for device-agent and ingestion-service in production."
  value       = data.aws_iot_endpoint.data_ats.endpoint_address
}

output "iot_topic_rule_name" {
  value = aws_iot_topic_rule.telemetry_to_sqs.name
}
