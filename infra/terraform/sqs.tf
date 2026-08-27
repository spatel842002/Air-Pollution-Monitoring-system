# Mirrors scripts/bootstrap_local_infra.py's local provisioning: a telemetry
# queue with a redrive policy to a dead-letter queue after N failed receives.

resource "aws_sqs_queue" "telemetry_dlq" {
  name = "${var.project_name}-telemetry-dlq"

  message_retention_seconds = 1209600 # 14 days -- max SQS retention, so a
  # failed batch can be inspected/replayed well after the fact.

  tags = var.tags
}

resource "aws_sqs_queue" "telemetry" {
  name                       = "${var.project_name}-telemetry"
  visibility_timeout_seconds = 30

  redrive_policy = jsonencode({
    deadLetterTargetArn = aws_sqs_queue.telemetry_dlq.arn
    maxReceiveCount     = var.telemetry_dlq_max_receive_count
  })

  tags = var.tags
}

resource "aws_sqs_queue_redrive_allow_policy" "telemetry_dlq" {
  queue_url = aws_sqs_queue.telemetry_dlq.id

  redrive_allow_policy = jsonencode({
    redrivePermission = "byQueue"
    sourceQueueArns   = [aws_sqs_queue.telemetry.arn]
  })
}
