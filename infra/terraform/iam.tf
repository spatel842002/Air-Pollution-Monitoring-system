# Least-privilege roles for the two workloads that talk to AWS directly.
# Both use IRSA-style assume-role trust (EKS OIDC) as the default shape;
# swap the trust policy for ECS task role trust if deploying on ECS instead
# -- see docs/account-activation-checklist.md.

variable "eks_oidc_provider_arn" {
  description = "ARN of the EKS cluster's OIDC identity provider, for IRSA trust policies. Leave null until the cluster exists -- these roles simply won't be usable without it, but `terraform validate` doesn't require it."
  type        = string
  default     = null
}

variable "eks_oidc_provider_url" {
  description = "The EKS OIDC provider URL without the https:// prefix, e.g. oidc.eks.us-east-1.amazonaws.com/id/XXXX."
  type        = string
  default     = null
}

locals {
  irsa_trust_enabled = var.eks_oidc_provider_arn != null && var.eks_oidc_provider_url != null
}

data "aws_iam_policy_document" "irsa_trust" {
  count = local.irsa_trust_enabled ? 1 : 0

  statement {
    effect  = "Allow"
    actions = ["sts:AssumeRoleWithWebIdentity"]

    principals {
      type        = "Federated"
      identifiers = [var.eks_oidc_provider_arn]
    }

    condition {
      test     = "StringEquals"
      variable = "${var.eks_oidc_provider_url}:sub"
      values   = ["system:serviceaccount:apms:processing-api"]
    }
  }
}

resource "aws_iam_role" "processing_api" {
  count = local.irsa_trust_enabled ? 1 : 0

  name               = "${var.project_name}-processing-api"
  assume_role_policy = data.aws_iam_policy_document.irsa_trust[0].json
  tags               = var.tags
}

data "aws_iam_policy_document" "processing_api" {
  statement {
    sid    = "ConsumeTelemetryQueue"
    effect = "Allow"
    actions = [
      "sqs:ReceiveMessage",
      "sqs:DeleteMessage",
      "sqs:GetQueueAttributes",
    ]
    resources = [aws_sqs_queue.telemetry.arn]
  }

  statement {
    sid    = "ReadWriteDynamoDbTables"
    effect = "Allow"
    actions = [
      "dynamodb:PutItem",
      "dynamodb:Query",
      "dynamodb:Scan",
    ]
    resources = [
      aws_dynamodb_table.device_readings.arn,
      aws_dynamodb_table.device_alerts.arn,
    ]
  }

  statement {
    sid    = "WriteHistoricalBatches"
    effect = "Allow"
    actions = [
      "s3:PutObject",
    ]
    resources = ["${aws_s3_bucket.historical_telemetry.arn}/historical/*"]
  }

  statement {
    sid       = "PublishAlertsToIotCore"
    effect    = "Allow"
    actions   = ["iot:Publish"]
    resources = ["arn:aws:iot:${var.aws_region}:*:topic/devices/*/alerts"]
  }
}

resource "aws_iam_role_policy" "processing_api" {
  count  = local.irsa_trust_enabled ? 1 : 0
  name   = "${var.project_name}-processing-api-policy"
  role   = aws_iam_role.processing_api[0].id
  policy = data.aws_iam_policy_document.processing_api.json
}

data "aws_iam_policy_document" "ingestion_service" {
  statement {
    sid       = "ForwardTelemetryToQueue"
    effect    = "Allow"
    actions   = ["sqs:SendMessage"]
    resources = [aws_sqs_queue.telemetry.arn]
  }
}

resource "aws_iam_role" "ingestion_service" {
  count = local.irsa_trust_enabled ? 1 : 0

  name               = "${var.project_name}-ingestion-service"
  assume_role_policy = data.aws_iam_policy_document.irsa_trust[0].json
  tags               = var.tags
}

resource "aws_iam_role_policy" "ingestion_service" {
  count  = local.irsa_trust_enabled ? 1 : 0
  name   = "${var.project_name}-ingestion-service-policy"
  role   = aws_iam_role.ingestion_service[0].id
  policy = data.aws_iam_policy_document.ingestion_service.json
}
