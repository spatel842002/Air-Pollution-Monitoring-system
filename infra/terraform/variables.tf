variable "aws_region" {
  description = "AWS region to deploy into."
  type        = string
  default     = "us-east-1"
}

variable "project_name" {
  description = "Short name used as a prefix for all resource names."
  type        = string
  default     = "apms"
}

variable "environment" {
  description = "Deployment environment name, e.g. \"production\", \"staging\"."
  type        = string
  default     = "production"
}

variable "telemetry_dlq_max_receive_count" {
  description = "Number of failed processing attempts before a message moves to the DLQ."
  type        = number
  default     = 5
}

variable "dynamodb_billing_mode" {
  description = "DynamoDB billing mode. PAY_PER_REQUEST avoids needing to size capacity for a portfolio-scale workload."
  type        = string
  default     = "PAY_PER_REQUEST"
}

variable "tags" {
  description = "Common tags applied to every resource."
  type        = map(string)
  default = {
    Project = "air-pollution-monitoring-system"
  }
}
