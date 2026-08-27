resource "aws_s3_bucket" "historical_telemetry" {
  bucket = "${var.project_name}-historical-telemetry-${data.aws_caller_identity.current.account_id}"
  tags   = var.tags
}

resource "aws_s3_bucket_public_access_block" "historical_telemetry" {
  bucket = aws_s3_bucket.historical_telemetry.id

  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_s3_bucket_server_side_encryption_configuration" "historical_telemetry" {
  bucket = aws_s3_bucket.historical_telemetry.id

  rule {
    apply_server_side_encryption_by_default {
      sse_algorithm = "AES256"
    }
  }
}

resource "aws_s3_bucket_lifecycle_configuration" "historical_telemetry" {
  bucket = aws_s3_bucket.historical_telemetry.id

  rule {
    id     = "expire-old-historical-batches"
    status = "Enabled"

    filter {
      prefix = "historical/"
    }

    expiration {
      days = 365
    }
  }
}

data "aws_caller_identity" "current" {}
