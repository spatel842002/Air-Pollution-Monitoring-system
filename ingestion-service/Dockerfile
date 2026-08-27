# Build context is the repo root (docker-compose.yml sets context: .) so this
# Dockerfile can copy contracts/, which ingestion-service validates telemetry
# against at runtime.
FROM python:3.11-slim AS deps
WORKDIR /app
COPY ingestion-service/requirements.txt ./
RUN pip install --no-cache-dir -r requirements.txt

COPY contracts/schemas/ /contracts/schemas/
ENV CONTRACTS_DIR=/contracts/schemas
COPY ingestion-service/pyproject.toml ./
COPY ingestion-service/src/ src/
RUN pip install --no-cache-dir --no-deps -e .

# `docker build --target test` runs lint/format/type-check/pytest (unit tests
# only -- integration tests need a real LocalStack and are skipped here) --
# the release-gate check for ingestion-service.
FROM deps AS test
COPY ingestion-service/requirements-dev.txt ./
RUN pip install --no-cache-dir -r requirements-dev.txt
COPY ingestion-service/tests/ tests/
RUN ruff check . && black --check . && mypy src && pytest -v -m "not integration"

FROM deps AS runtime
RUN useradd --uid 10001 --create-home appuser
USER appuser
ENTRYPOINT ["ingestion-service"]
