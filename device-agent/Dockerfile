# Build context is the repo root (docker-compose.yml sets context: .) so this
# Dockerfile can copy contracts/, which device-agent validates messages
# against at runtime.
FROM python:3.11-slim AS deps
WORKDIR /app
COPY device-agent/requirements.txt ./
RUN pip install --no-cache-dir -r requirements.txt

COPY contracts/schemas/ /contracts/schemas/
ENV CONTRACTS_DIR=/contracts/schemas
COPY device-agent/pyproject.toml ./
COPY device-agent/src/ src/
RUN pip install --no-cache-dir --no-deps -e .

# `docker build --target test` runs lint/format/type-check/pytest -- the
# release-gate check for device-agent.
FROM deps AS test
COPY device-agent/requirements-dev.txt ./
RUN pip install --no-cache-dir -r requirements-dev.txt
COPY device-agent/tests/ tests/
RUN ruff check . && black --check . && mypy src && pytest -v

FROM deps AS runtime
RUN useradd --uid 10001 --create-home appuser
USER appuser
ENTRYPOINT ["device-agent"]
CMD ["--mode", "simulate"]
