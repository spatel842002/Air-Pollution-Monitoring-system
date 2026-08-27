# Mirrors scripts/bootstrap_local_infra.py's local table definitions --
# see docs/data-model.md for the access-pattern rationale.

resource "aws_dynamodb_table" "device_readings" {
  name         = "${var.project_name}-device_readings"
  billing_mode = var.dynamodb_billing_mode
  hash_key     = "device_id"
  range_key    = "timestamp"

  attribute {
    name = "device_id"
    type = "S"
  }

  attribute {
    name = "timestamp"
    type = "S"
  }

  point_in_time_recovery {
    enabled = true
  }

  tags = var.tags
}

resource "aws_dynamodb_table" "device_alerts" {
  name         = "${var.project_name}-device_alerts"
  billing_mode = var.dynamodb_billing_mode
  hash_key     = "device_id"
  range_key    = "raised_at_alert_id"

  attribute {
    name = "device_id"
    type = "S"
  }

  attribute {
    name = "raised_at_alert_id"
    type = "S"
  }

  point_in_time_recovery {
    enabled = true
  }

  tags = var.tags
}
