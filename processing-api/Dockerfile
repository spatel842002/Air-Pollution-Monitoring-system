# Build context is the repo root (docker-compose.yml sets context: .) for
# consistency with the other services' Dockerfiles.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src
COPY processing-api/ProcessingApi.sln processing-api/
COPY processing-api/src/ProcessingApi/ProcessingApi.csproj processing-api/src/ProcessingApi/
COPY processing-api/tests/ProcessingApi.Tests/ProcessingApi.Tests.csproj processing-api/tests/ProcessingApi.Tests/
RUN dotnet restore processing-api/ProcessingApi.sln

FROM restore AS source
COPY processing-api/src/ processing-api/src/
COPY processing-api/tests/ processing-api/tests/

# `docker build --target test` runs the full xUnit suite and fails the build
# on any failing test -- this is the release-gate check for processing-api.
FROM source AS test
RUN dotnet test processing-api/ProcessingApi.sln --no-restore --logger "console;verbosity=normal"

FROM source AS publish
RUN dotnet publish processing-api/src/ProcessingApi/ProcessingApi.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN useradd --uid 10001 --create-home appuser
COPY --from=publish /app .
USER appuser
EXPOSE 8080
ENTRYPOINT ["dotnet", "ProcessingApi.dll"]
