# Security policy

## Supported versions

This is a portfolio project with a single rolling `main` branch -- only the
latest commit is supported. There are no maintained release branches.

## Reporting a vulnerability

Please report security issues privately by emailing
**satyam.patel8294@gmail.com** rather than opening a public issue. Include
enough detail to reproduce the issue. Response time is best-effort (this is
a personal project, not a funded/staffed one).

## Known limitations (not vulnerabilities to report, already documented)

See [docs/security.md](docs/security.md) for the full threat model,
including:

- No authentication on `processing-api`'s REST API or SignalR hub (a
  deliberate, documented scope decision for a portfolio-scale demo with no
  sensitive data involved -- do not deploy publicly without adding auth).
- Local Mosquitto broker runs with anonymous access (acceptable only because
  it's confined to the Docker Compose network, never internet-exposed).
- `device-agent`'s TLS client-certificate wiring for AWS IoT Core mutual TLS
  is not yet implemented -- see
  [docs/account-activation-checklist.md](docs/account-activation-checklist.md).

## Security controls in place

- No secrets committed (`.gitignore` excludes `.env*`, `*.pem`, `*.key`,
  `*.crt`; `.env.example` has no real values).
- JSON Schema validation of every device message at two independent points
  (device-agent before publish, ingestion-service before forwarding).
- CI runs a secret scan (gitleaks) and a dependency/vulnerability audit on
  every push -- see `.github/workflows/ci.yml`.
- Every container runs as a non-root user.
