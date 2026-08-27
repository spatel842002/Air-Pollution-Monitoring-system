# Account activation checklist

Everything in this repository runs locally with no hosted account. This is
the complete list of what remains **account/infrastructure creation only**
before a real deployment -- no application code, adapter, schema, test, or
CI step is missing behind any of these.

## 1. AWS account + IAM

| Item | Required? | Notes |
|---|---|---|
| AWS account | Required | |
| IAM permissions to run `terraform apply` | Required | Needs to create IAM roles/policies, SQS, DynamoDB, S3, IoT Core resources -- an admin or a scoped deployment role |
| Terraform remote state backend (S3 bucket + DynamoDB lock table, or Terraform Cloud) | Required before a real team `apply` | Uncomment the `backend "s3"` block in `infra/terraform/versions.tf` and fill in your bucket |

**Cost risk**: SQS/DynamoDB (PAY_PER_REQUEST)/S3/IoT Core at this project's
demo traffic volume are all within (or very close to) AWS's perpetual free
tier. There is no expensive resource in `infra/terraform` -- no NAT gateway,
no RDS, no always-on compute beyond whatever you choose to host
`processing-api`/`dashboard` on (see #4).

**Cleanup**: `terraform destroy` removes every resource this module creates.

## 2. Terraform apply

```bash
cd infra/terraform
terraform init
terraform plan   # review before applying anything
terraform apply
```

Resource names created (default `project_name = "apms"`):

| Resource | Name |
|---|---|
| SQS queue | `apms-telemetry` |
| SQS DLQ | `apms-telemetry-dlq` |
| DynamoDB table | `apms-device_readings` |
| DynamoDB table | `apms-device_alerts` |
| S3 bucket | `apms-historical-telemetry-{account_id}` |
| IoT topic rule | `apms_telemetry_to_sqs` |

Take the `terraform output` values (`telemetry_queue_url`,
`dynamodb_table_readings`, `dynamodb_table_alerts`, `s3_historical_bucket`,
`iot_data_ats_endpoint`) and set them as the corresponding environment
variables (see [docs/environment-variables.md](environment-variables.md)) --
with the `*_ENDPOINT_URL` local-override variables left **unset**.

## 3. AWS IoT Core device enrollment (per physical device)

| Step | Command/console action |
|---|---|
| Create a Thing | `aws iot create-thing --thing-name <device-id>` |
| Create a certificate + key pair | `aws iot create-keys-and-certificate --set-as-active` -- store the private key on the device only, never in this repo |
| Create the IoT policy from the template | `terraform output -raw iot_device_policy_template \| aws iot create-policy --policy-name <device-id>-policy --policy-document file:///dev/stdin` |
| Attach policy + certificate to the Thing | `aws iot attach-policy` / `aws iot attach-thing-principal` |
| Configure `device-agent` | `MQTT_HOST=<iot_data_ats_endpoint output>`, `MQTT_PORT=8883`, `MQTT_TLS=true`, plus the device certificate/key referenced from `device-agent`'s TLS configuration (not yet wired as a CLI flag -- see the note below) |

**Known gap**: `device_agent/mqtt_client.py`'s `MqttPublisher.__init__` calls
`self._client.tls_set()` with no arguments when `use_tls=True`, which uses
the system CA trust store for the *broker's* certificate but does not yet
load a client certificate/key for AWS IoT Core's mutual-TLS device auth.
Wiring `DEVICE_CERT_PATH`/`DEVICE_KEY_PATH`/`DEVICE_CA_PATH` through to
`tls_set(certfile=..., keyfile=..., ca_certs=...)` is a small, contained
change but has not been made or tested against a real IoT Core endpoint --
do this and verify a real device connection before relying on it.

## 4. Compute + ingress for processing-api and dashboard

| Item | Required? | Notes |
|---|---|---|
| Somewhere to run `processing-api`'s container | Required | ECS Fargate, EKS, or a single EC2/Lightsail instance behind an ALB -- `infra/terraform/iam.tf`'s IRSA trust policy assumes EKS by default; adjust for ECS task role trust otherwise |
| Somewhere to serve `dashboard`'s static build | Required | S3+CloudFront, or the same container host behind the same ALB |
| TLS certificate | Required for any public exposure | ACM certificate on the ALB/CloudFront |
| Managed Redis (ElastiCache, or any Redis-compatible managed service) | Required | `REDIS_URL` |
| DNS record | Required for a real domain | |

## 5. Observability backend (optional)

| Item | Required? | Notes |
|---|---|---|
| Datadog / Azure Monitor / Grafana Cloud account | Optional | Point `OTEL_EXPORTER_OTLP_ENDPOINT` (+ `OTEL_EXPORTER_OTLP_HEADERS` for auth) at the hosted collector -- no code change |

## 6. Verification after activation

```bash
terraform output                              # confirm resource names/URLs
aws sqs get-queue-attributes --queue-url <telemetry_queue_url>
aws dynamodb describe-table --table-name apms-device_readings
aws s3 ls s3://<s3_historical_bucket>
curl https://<your-deployed-processing-api>/readyz   # expect {"status":"ready",...}
```

If `/readyz` reports any dependency as unreachable, its section above is the
one still misconfigured.
