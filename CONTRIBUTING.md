# Contributing

This is a personal portfolio project, but issues and pull requests are
welcome.

## Getting set up

See [docs/local-development.md](docs/local-development.md) -- `docker
compose up -d --build` is the whole setup.

## Before opening a PR

Run the relevant service's gate locally (or let CI run it, then fix what's
red):

```bash
# device-agent / ingestion-service
cd <service> && .venv/Scripts/python -m ruff check . && .venv/Scripts/python -m black --check . \
  && .venv/Scripts/python -m mypy src && .venv/Scripts/python -m pytest -v

# processing-api (no local .NET SDK required)
docker build --target test -f processing-api/Dockerfile -t apms-processing-api-test .

# dashboard
cd dashboard && npm run lint && npm run test && npm run build
```

See [docs/testing.md](docs/testing.md) for the full picture and
[docs/local-development.md](docs/local-development.md) for per-service setup.

## Commit style

Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`)
-- see the existing git history for examples.

## Scope boundaries

- Don't add features, dependencies, or abstractions beyond what an issue
  actually asks for.
- Don't weaken a lint rule, type check, or test to make CI pass -- fix the
  underlying issue.
- Any change to the MQ-7/MQ-135 calibration math or the alert threshold
  defaults should update [docs/calibration.md](docs/calibration.md) /
  [docs/runbook.md](docs/runbook.md) in the same PR.
- New environment variables must be added to `.env.example` and
  [docs/environment-variables.md](docs/environment-variables.md), and
  validated at startup (fail-fast, not a silent default) unless a sensible
  default genuinely exists.

## Reporting a security issue

See [SECURITY.md](SECURITY.md) -- please don't open a public issue for a
vulnerability.
