# Keystone

Keystone is a secure team workspace API built on .NET 8 minimal APIs. It is designed as a reference project for maintainable, secure, and observable backend services.

## What this repo is

A practical starter for teams who want a clean minimal API baseline with production‑grade patterns baked in.

It demonstrates:

- Feature‑folder (vertical slice) organization.
- JWT + API key auth with policy‑based authorization.
- Idempotency, auditing, and outbox patterns.
- Structured logging, metrics, and security headers.
- Central package management and warnings‑as‑errors.

## Quickstart

Prereqs:

- .NET 8 SDK
- Docker (optional)
- SQLite (bundled via EF Core)

Run locally:

```
dotnet restore

dotnet ef database update --project src/Keystone.Api --startup-project src/Keystone.Api

dotnet run --project src/Keystone.Api
```

Run tests:

```
dotnet test
```

Run with Docker:

```
docker compose -f docker/docker-compose.yml up --build
```

Where to access:

- Base URL: `http://localhost:5000` or `https://localhost:5001` (default Kestrel ports)
- Swagger UI (Development only): `/swagger`
- Metrics: `/metrics`

## How the API works (high level)

Request lifecycle (see `src/Keystone.Api/Program.cs`):

- Serilog request logging and exception handling (`src/Keystone.Api/Infrastructure/Errors/ExceptionHandlingMiddleware.cs`).
- Security headers (`src/Keystone.Api/Infrastructure/Security/SecurityHeadersPolicy.cs`).
- Auth + authorization (fallback policy is secure by default).
- Idempotency middleware for annotated endpoints (`src/Keystone.Api/Infrastructure/Idempotency/IdempotencyMiddleware.cs`).
- Minimal API endpoint execution (feature folders).
- EF Core persistence (`src/Keystone.Api/Data/AppDbContext.cs`).
- Result mapping to consistent HTTP responses (`src/Keystone.Api/Infrastructure/Results/ResultHttpMapper.cs`).
- Auditing + outbox side effects during SaveChanges (`src/Keystone.Api/Data/Interceptors/*.cs`).

## Feature folders (vertical slice)

Each feature lives in its own folder with endpoints, DTOs, and validators. Example:

- `src/Keystone.Api/Features/Invites/Create/`

To add a feature:

1) Create a folder under `src/Keystone.Api/Features/<FeatureName>/...`
2) Add endpoint + DTOs + validator
3) Map the endpoint in `src/Keystone.Api/Program.cs`

## Authentication and authorization

- JWT flow: register/login → bearer token.
- API key flow: `XApiKey` header.
- Scheme selection: policy scheme in `src/Keystone.Api/Program.cs` uses API key when `XApiKey` is present, otherwise JWT. If both are present, API key wins.
- Fallback policy is secure by default (all endpoints require auth unless explicitly marked `AllowAnonymous`).
- 401/403 responses are consistently shaped as JSON via `src/Keystone.Api/Infrastructure/Security/ApiAuthorizationMiddlewareResultHandler.cs`.

## Core endpoints

### Auth

- POST `/api/auth/register`
- POST `/api/auth/login`

### Organizations

- GET `/api/orgs`
- POST `/api/orgs`
- DELETE `/api/orgs/{orgId:guid}`

### Memberships

- GET `/api/orgs/{orgId:guid}/members`
- PATCH `/api/orgs/{orgId:guid}/members/{userId:guid}/role`

### Invites

- POST `/api/orgs/{orgId:guid}/invites`
- GET `/api/orgs/{orgId:guid}/invites`
- POST `/api/invites/accept`

### Projects

- POST `/api/orgs/{orgId:guid}/projects`
- GET `/api/orgs/{orgId:guid}/projects`
- GET `/api/projects/{projectId:guid}`
- DELETE `/api/projects/{projectId:guid}`

### Tasks

- POST `/api/projects/{projectId:guid}/tasks`
- GET `/api/projects/{projectId:guid}/tasks`
- PATCH `/api/tasks/{taskId:guid}`
- DELETE `/api/tasks/{taskId:guid}`

### Labels

- POST `/api/orgs/{orgId:guid}/labels`
- GET `/api/orgs/{orgId:guid}/labels`
- POST `/api/tasks/{taskId:guid}/labels`
- DELETE `/api/tasks/{taskId:guid}/labels/{labelId:guid}`

### Comments

- POST `/api/tasks/{taskId:guid}/comments`
- GET `/api/tasks/{taskId:guid}/comments`

### Attachments (metadata)

- POST `/api/tasks/{taskId:guid}/attachments`
- GET `/api/tasks/{taskId:guid}/attachments`

### API keys

- POST `/api/orgs/{orgId:guid}/apikeys`
- GET `/api/orgs/{orgId:guid}/apikeys`
- DELETE `/api/apikeys/{apiKeyId:guid}`

### Health

- GET `/health/live`
- GET `/health/ready`

## Invite RSVP flow

- Accept endpoint is anonymous: `POST /api/invites/accept`.
- Token is validated by hashing and comparing to stored hash (`src/Keystone.Api/Features/Invites/Accept/AcceptInviteEndpoint.cs`).
- Accept is single‑use and idempotent.
- Error codes:
  - `InvalidInviteToken`
  - `InviteExpired`
  - `InviteAlreadyAccepted`
  - `IdempotencyKeyReuse`
- Invite acceptance emits audit + outbox events (`src/Keystone.Api/Data/Interceptors/AuditSaveChangesInterceptor.cs`, `src/Keystone.Api/Data/Interceptors/OutboxSaveChangesInterceptor.cs`).

## Observability: logs vs metrics vs audits

Logs (developer diagnostics)

- Serilog request logging + structured templates (`src/Keystone.Api/Program.cs`).
- Per‑request context scope (`src/Keystone.Api/Infrastructure/Logging/LogEnrichmentMiddleware.cs`).

Metrics (operational signals)

- OpenTelemetry metrics pipeline in `src/Keystone.Api/Program.cs`.
- Custom counters in `src/Keystone.Api/Infrastructure/Telemetry/KeystoneMetrics.cs`:
  - `keystone.invites.accepted`
  - `keystone.projects.created`
  - `keystone.apikeys.created`
- Prometheus endpoint: `GET /metrics` (anonymous).

Audits (business/security events)

- Persisted in `AuditEvents` (see `src/Keystone.Core/Entities/AuditEvent.cs`).

## Reliability patterns (reference map)

- Warnings as errors + nullable: `Directory.Build.props`
- Central package management: `Directory.Packages.props`
- DI validation (ValidateOnBuild/ValidateScopes): `src/Keystone.Api/Program.cs`
- Serilog provider + ILogger usage: `src/Keystone.Api/Program.cs`, `src/Keystone.Api/Infrastructure/Logging/LogEnrichmentMiddleware.cs`
- Exception handling + error envelope: `src/Keystone.Api/Infrastructure/Errors/ExceptionHandlingMiddleware.cs`, `src/Keystone.Api/Infrastructure/Errors/ApiErrorResponse.cs`
- Consistent 401/403 shape: `src/Keystone.Api/Infrastructure/Security/ApiAuthorizationMiddlewareResultHandler.cs`
- FluentValidation: validators in `src/Keystone.Api/Features/**/**Validator.cs`
- Security headers: `src/Keystone.Api/Infrastructure/Security/SecurityHeadersPolicy.cs`, `src/Keystone.Api/Program.cs`
- Remove server header: `src/Keystone.Api/Program.cs` (Kestrel config)
- Auditing: `src/Keystone.Api/Data/Interceptors/AuditSaveChangesInterceptor.cs`
- Outbox pattern: `src/Keystone.Api/Data/Interceptors/OutboxSaveChangesInterceptor.cs`, `src/Keystone.Api/Infrastructure/Background/OutboxProcessor.cs`
- Idempotency: `src/Keystone.Api/Infrastructure/Idempotency/IdempotencyMiddleware.cs`, `src/Keystone.Core/Entities/IdempotencyRecord.cs`
- Soft delete + global query filters: `src/Keystone.Api/Data/AppDbContext.cs`, `src/Keystone.Core/Abstractions/ISoftDeletable.cs`
- Rate limiting (auth endpoints, Test bypass): `src/Keystone.Api/Program.cs`
- Result mapping: `src/Keystone.Api/Infrastructure/Results/ResultHttpMapper.cs`
- Metrics: `src/Keystone.Api/Program.cs`, `src/Keystone.Api/Infrastructure/Telemetry/KeystoneMetrics.cs`

## Configuration

Defaults live under `AppSettings` in `src/Keystone.Api/appsettings.json`:
- `Jwt.AccessTokenMinutes`
- `Outbox.BatchSize`, `Outbox.IntervalSeconds`
- `RateLimiting.AuthPermitLimit`, `RateLimiting.AuthWindowSeconds`, `RateLimiting.AuthQueueLimit`

Development EF Core SQL logging is enabled in `src/Keystone.Api/appsettings.Development.json`.

## Testing strategy

- Unit tests cover validators: `tests/Keystone.Tests.Unit`
- Integration tests run against `WebApplicationFactory`: `tests/Keystone.Tests.Integration`
- Invite flow tests validate idempotency, audit, outbox, and error codes: `tests/Keystone.Tests.Integration/Features/InvitesTests.cs`

## CI

GitHub Actions pipeline: `.github/workflows/ci.yml`

## Team workflow (recommended)

These practices are not enforced by code, but they align with how this repo is structured and tested:

- Trunk-based development: short-lived branches, frequent merges, avoid long-running environment branches.
- PR discipline: require CI to be green (restore/build/test) before merge.
- Build once, deploy many: promote the same artifact through environments.
- Small batches: ship frequently to reduce risk and improve feedback.
- Feature flags where needed to decouple deploy from release.

## Docker

- Dockerfile: `docker/Dockerfile`
- Compose: `docker/docker-compose.yml`

## Troubleshooting

- 401 vs 403: authentication vs authorization (both are JSON‑shaped).
- `IdempotencyKeyReuse`: same idempotency key with different payload.
- SQLite file location: `src/Keystone.Api/keystone.db`
- EF SQL logging: enabled only in Development via `src/Keystone.Api/appsettings.Development.json`.

## Contributing and license

- No license file yet. Add one if open sourcing.
- Contributions welcome: open a PR with tests updated.
