terraform {
  required_version = ">= 1.9.0"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.62"
    }
  }

  # Uncomment and configure before any real `terraform apply` -- state must
  # not be local for a team/production deployment. Left commented so
  # `terraform validate` doesn't require real backend credentials.
  # backend "s3" {
  #   bucket = "REPLACE_WITH_YOUR_TFSTATE_BUCKET"
  #   key    = "air-pollution-monitoring-system/terraform.tfstate"
  #   region = "us-east-1"
  # }
}

provider "aws" {
  region = var.aws_region
}
