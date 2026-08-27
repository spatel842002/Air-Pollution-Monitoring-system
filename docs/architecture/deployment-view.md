# Deployment view

Component view (what talks to what) is in [docs/architecture.md](../architecture.md).
This is the deployment topology -- what actually runs where.

## Local (docker-compose.yml)

```mermaid
flowchart TB
    subgraph host["Docker Compose network: apms_default"]
        mosquitto["mosquitto:1883"]
        localstack["localstack:4566\n(SQS)"]
        dynamodb["dynamodb-local:8000"]
        minio["minio:9000/9001"]
        redis["redis:6379"]
        otel["otel-collector:4317/4318/8889"]
        prometheus["prometheus:9090"]
        grafana["grafana:3000"]
        bootstrap["bootstrap\n(one-shot, provisions SQS/DynamoDB/S3)"]
        sim["device-agent-sim"]
        ingestion["ingestion-service"]
        api["processing-api:8080"]
        dash["dashboard (nginx):80"]
    end

    sim --> mosquitto
    ingestion --> mosquitto
    ingestion --> localstack
    api --> localstack
    api --> dynamodb
    api --> minio
    api --> redis
    api --> mosquitto
    api --> otel
    dash -- proxies /api, /hubs --> api
    prometheus -- scrapes --> api
    prometheus -- scrapes --> otel
    grafana -- queries --> prometheus
```

Host port mappings: dashboard `8081->80`, processing-api `8080->8080`,
Grafana `3001->3000`, Prometheus `9090->9090`, MinIO `9000-9001`, Mosquitto
`1883`, DynamoDB Local `8000`, LocalStack `4566`, Redis `6379`.

## Production (target shape -- not deployed by this project)

```mermaid
flowchart TB
    devices["Physical devices\n(X.509 certs)"] -- MQTT/TLS --> iot["AWS IoT Core"]
    iot -- topic rule --> sqs[("SQS + DLQ")]
    sqs --> api1["processing-api\n(replica 1)"]
    sqs --> api2["processing-api\n(replica 2+)"]
    api1 --> ddb[("DynamoDB")]
    api2 --> ddb
    api1 --> s3[("S3")]
    api2 --> s3
    api1 <--> elasticache[("ElastiCache Redis\n(pub/sub + SignalR backplane)")]
    api2 <--> elasticache
    alb["Application Load Balancer (TLS)"] --> api1
    alb --> api2
    dashboard["dashboard\n(S3+CloudFront or same ALB)"] --> alb
    users["Browsers"] --> dashboard
    api1 -.OTLP.-> observability["Hosted observability backend"]
    api2 -.OTLP.-> observability
```

See [docs/deployment.md](../deployment.md) for what's already wired in code
(`infra/terraform`, environment-variable endpoint overrides) versus what
remains account/infrastructure creation
([docs/account-activation-checklist.md](../account-activation-checklist.md)).
