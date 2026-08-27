# Troubleshooting

Real issues hit (and fixed) while building this project, kept here because
they'll recur for anyone else running it fresh.

## `localstack` container exits immediately with a license error

```
License activation failed! ...No credentials were found in the environment.
```

LocalStack's `2025.x`/`2026.x` "year" version scheme requires a free
`LOCALSTACK_AUTH_TOKEN` even for Community-edition-only services like SQS.
This project pins `localstack/localstack:4.6.0` (the last classic-versioned
release line) specifically to avoid needing any LocalStack account. If you
change the pinned tag, re-verify `docker compose logs localstack` shows
`Ready.`, not a license error.

## `processing-api` starts but never accepts HTTP connections

No crash, no exception logged, container stays "Up", CPU near-idle,
`curl http://localhost:8080/healthz` returns "Empty reply from server". This
happened during development and the root cause was a DI registration bug:
`CompositeAlertPublisher` (an `IAlertPublisher` implementation) was *also*
registered under the `IAlertPublisher` service type, so its constructor's
`sp.GetServices<IAlertPublisher>()` call resolved its own registration again,
which called the same factory again, forever -- and because that happens
during singleton-hosted-service construction (part of `IHost.StartAsync`),
it silently blocked Kestrel from ever binding, before any logger was even
reachable to report it.

**How it was diagnosed**: temporary `Console.WriteLine` markers (not
`ILogger`, since if logging infrastructure itself isn't up yet, you won't
see anything) placed around `builder.Build()`, `app.Run()`, and inside each
suspect hosted service's `ExecuteAsync`, rebuilding and re-running after each
one to bisect where execution actually stopped.

**Fix**: `MqttAlertPublisher`/`RedisAlertPublisher` are now registered under
their own concrete types; `CompositeAlertPublisher` is the *only*
`IAlertPublisher` registration, built from those two concrete instances
directly instead of `GetServices<IAlertPublisher>()`. See
`ProcessingApi/Program.cs`.

If you hit a similar silent hang after modifying DI registrations, suspect a
factory that resolves `IEnumerable<TInterface>` (or any single `TInterface`)
where it is *also* registered as an implementation of `TInterface`.

## `HistoricalBatchFlushService` fails with `AmazonS3Exception: The Access Key Id you provided does not exist`

`processing-api` was using the same `AWS_ACCESS_KEY_ID`/`AWS_SECRET_ACCESS_KEY`
(`test`/`test`, which LocalStack and DynamoDB Local accept unconditionally)
for the S3 client too -- but MinIO actually validates credentials against its
own `MINIO_ROOT_USER`/`MINIO_ROOT_PASSWORD`. Fixed by adding separate
`S3_ACCESS_KEY_ID`/`S3_SECRET_ACCESS_KEY` options
(`ProcessingApi/Options/ProcessingOptions.cs`), wired to
`MINIO_ROOT_USER`/`MINIO_ROOT_PASSWORD` in `docker-compose.yml`.

## `dotnet-tools not installed` / can't run `dotnet build` locally

You don't need a local .NET SDK to work on `processing-api` -- every gate
command (`dotnet restore`, `dotnet build`, `dotnet test`, `dotnet publish`)
runs inside the containerized SDK via `docker build --target test -f
processing-api/Dockerfile .` (see `processing-api/Dockerfile`'s multi-stage
layout). The same applies to Terraform (`hashicorp/terraform` image) if you
don't have the CLI installed locally.

## npm install fails with an ERESOLVE peer-dependency conflict on `typescript`

`typescript-eslint` had not yet published support for TypeScript 7.x's peer
range at the time this project pinned its dependencies. `dashboard/package.json`
pins `typescript` to the latest 6.x release (`6.0.3`) for that reason --
check `npm view typescript-eslint peerDependencies` before bumping past it.

## Vitest: `TestingLibraryElementError: Found multiple elements`

React Testing Library's automatic `cleanup()` between tests only
self-registers when it detects Vitest's *global* `afterEach` (i.e. when
`test.globals: true` is set, or when `describe`/`it`/`expect` are used as
ambient globals rather than imported). This project imports them explicitly
from `"vitest"` instead, so `dashboard/src/test/setup.ts` wires `cleanup()`
into an explicit `afterEach` by hand. If you add a new test file and see
elements from a previous test still in the DOM, check that this setup file
is still referenced by `vite.config.ts`'s `test.setupFiles`.
