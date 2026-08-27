# AWS IoT Core: routes devices/+/telemetry to the SQS queue, mirroring what
# ingestion-service's MQTT subscriber does against the local Mosquitto broker
# -- see docs/mqtt-topics.md and docs/architecture.md.

data "aws_iam_policy_document" "iot_rule_trust" {
  statement {
    effect  = "Allow"
    actions = ["sts:AssumeRole"]

    principals {
      type        = "Service"
      identifiers = ["iot.amazonaws.com"]
    }
  }
}

resource "aws_iam_role" "iot_topic_rule" {
  name               = "${var.project_name}-iot-topic-rule"
  assume_role_policy = data.aws_iam_policy_document.iot_rule_trust.json
  tags               = var.tags
}

data "aws_iam_policy_document" "iot_topic_rule_sqs" {
  statement {
    effect    = "Allow"
    actions   = ["sqs:SendMessage"]
    resources = [aws_sqs_queue.telemetry.arn]
  }
}

resource "aws_iam_role_policy" "iot_topic_rule_sqs" {
  name   = "${var.project_name}-iot-topic-rule-sqs"
  role   = aws_iam_role.iot_topic_rule.id
  policy = data.aws_iam_policy_document.iot_topic_rule_sqs.json
}

resource "aws_iot_topic_rule" "telemetry_to_sqs" {
  name        = "${replace(var.project_name, "-", "_")}_telemetry_to_sqs"
  description = "Routes devices/+/telemetry to the SQS queue ingestion-service consumes locally."
  enabled     = true
  sql         = "SELECT * FROM 'devices/+/telemetry'"
  sql_version = "2016-03-23"

  sqs {
    queue_url  = aws_sqs_queue.telemetry.url
    role_arn   = aws_iam_role.iot_topic_rule.arn
    use_base64 = false
  }
}

# Reusable IoT policy template: attach one per-device certificate to a
# policy generated from this document (with device_id substituted), so each
# device can only publish/subscribe on its own three topics -- never another
# device's. Actual per-device certificate + policy attachment happens at
# enrollment time (see docs/account-activation-checklist.md), not via one
# Terraform resource per device.
data "aws_iot_endpoint" "data_ats" {
  endpoint_type = "iot:Data-ATS"
}

output "iot_device_policy_template" {
  description = "IoT policy JSON template. Replace $${device_id} (via IoT policy variables, resolved from the certificate's Thing name at connect time) when attaching to a device certificate."
  value = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Effect   = "Allow"
        Action   = "iot:Connect"
        Resource = "arn:aws:iot:${var.aws_region}:*:client/$${iot:Connection.Thing.ThingName}"
      },
      {
        Effect = "Allow"
        Action = "iot:Publish"
        Resource = [
          "arn:aws:iot:${var.aws_region}:*:topic/devices/$${iot:Connection.Thing.ThingName}/telemetry",
        ]
      },
      {
        Effect = "Allow"
        Action = "iot:Subscribe"
        Resource = [
          "arn:aws:iot:${var.aws_region}:*:topicfilter/devices/$${iot:Connection.Thing.ThingName}/commands",
          "arn:aws:iot:${var.aws_region}:*:topicfilter/devices/$${iot:Connection.Thing.ThingName}/alerts",
        ]
      },
      {
        Effect = "Allow"
        Action = "iot:Receive"
        Resource = [
          "arn:aws:iot:${var.aws_region}:*:topic/devices/$${iot:Connection.Thing.ThingName}/commands",
          "arn:aws:iot:${var.aws_region}:*:topic/devices/$${iot:Connection.Thing.ThingName}/alerts",
        ]
      },
    ]
  })
}
