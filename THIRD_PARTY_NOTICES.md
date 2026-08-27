# Third-party notices

This project's own code is MIT-licensed (see [LICENSE](LICENSE)). It depends
on the third-party packages and container images below. Exact pinned
versions are in each service's `requirements*.txt` / `.csproj` /
`package.json`.

## Python (device-agent, ingestion-service)

| Package | License |
|---|---|
| paho-mqtt | EPL-2.0 / EDL-1.0 (dual) |
| jsonschema | MIT |
| boto3, botocore | Apache-2.0 |
| pytest | MIT |
| moto | Apache-2.0 |
| ruff | MIT |
| black | MIT |
| mypy | MIT |
| adafruit-circuitpython-ads1x15, adafruit-blinka (hardware-only extra) | MIT |

## .NET (processing-api)

| Package | License |
|---|---|
| MQTTnet | MIT |
| AWSSDK.SQS, AWSSDK.DynamoDBv2, AWSSDK.S3 | Apache-2.0 |
| StackExchange.Redis | MIT |
| Microsoft.AspNetCore.SignalR.StackExchangeRedis | MIT |
| OpenTelemetry .NET (Extensions.Hosting, Instrumentation.*, Exporter.*) | Apache-2.0 |
| Swashbuckle.AspNetCore | MIT |
| xunit, xunit.runner.visualstudio | Apache-2.0 |
| Shouldly | BSD-3-Clause |

**Note on a library not used**: an earlier draft of the test suite used
FluentAssertions, whose v8+ license (Xceed's "Community License Agreement")
restricts use to non-commercial purposes. Even though this project qualifies
as non-commercial, the tests were switched to **Shouldly** (BSD-3-Clause,
unrestricted) instead, so nobody reusing this code under the MIT license
above inherits an extra, more restrictive license condition through the test
suite.

## Node / React (dashboard)

| Package | License |
|---|---|
| react, react-dom | MIT |
| recharts | MIT |
| @microsoft/signalr | MIT (part of ASP.NET Core / .NET Foundation) |
| vite, @vitejs/plugin-react | MIT |
| vitest, @vitest/coverage-v8 | MIT |
| @testing-library/react, @testing-library/jest-dom, @testing-library/user-event | MIT |
| eslint, typescript-eslint, @eslint/js | MIT |
| typescript | Apache-2.0 |

## Container base images

| Image | License / source |
|---|---|
| `eclipse-mosquitto` | EPL-2.0 / EDL-1.0 |
| `localstack/localstack` (Community edition, pinned to `4.6.0`) | Apache-2.0 |
| `amazon/dynamodb-local` | Amazon Software License |
| `minio/minio` | AGPL-3.0 (server) -- used unmodified, as a local development dependency only, never distributed as part of this project's own code |
| `redis` | RSALv2 / SSPLv1 (Redis 7+ dual license) -- used unmodified as an infrastructure dependency |
| `otel/opentelemetry-collector-contrib` | Apache-2.0 |
| `prom/prometheus` | Apache-2.0 |
| `grafana/grafana` | AGPL-3.0 -- used unmodified, as a local development dependency only |
| `python:3.11-slim`, `mcr.microsoft.com/dotnet/sdk:10.0`, `mcr.microsoft.com/dotnet/aspnet:10.0`, `node:24-alpine`, `nginx:1.27-alpine` | Respective upstream licenses (Python Software Foundation, MIT, BSD-2-Clause) |
| `hashicorp/terraform` (used only for `fmt`/`validate`, not shipped) | BUSL-1.1 |

None of the above images or their source is modified or redistributed by
this project -- they are pulled and run as-is via `docker-compose.yml` and
Dockerfile `FROM` lines.

## Datasets / calibration curves

The MQ-7/MQ-135 curve-fit coefficients in `device_agent/mq_calc.py` are
derived from the sensors' publicly published datasheets (manufacturer
sensitivity graphs), not from any licensed or proprietary dataset. See
[docs/calibration.md](docs/calibration.md) for the full methodology and
limitations.

## Media

The one screenshot under `docs/assets/` is an original capture of this
project's own running dashboard, taken during development -- not third-party
media.
