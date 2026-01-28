# Keystone Architecture

This document explains Keystone's architecture and the rationale behind its core design choices. It is intended as a long-term reference for maintainers and teams using Keystone as a template.

## 1) Purpose and scope

Keystone is a secure team workspace API built on .NET 8 minimal APIs. It is designed for maintainability, predictable errors, and testable cross-cutting concerns.

Design goals:
- Secure by default (authorization fallback policy, consistent error envelopes).
- Maintainable feature folders (vertical slices).
- Predictable errors and consistent mapping to HTTP responses.
- Testable cross-cutting concerns (idempotency, audit, outbox).

Non-goals:
- UI or front-end application.
- External message broker.
- Production deployment scripts (beyond CI).

## 2) System context

Clients call the API using JWT (browser or mobile) or API key (automation). Keystone persists data in SQLite via EF Core and can run locally or via Docker.

System context diagram (renderer-safe):
```mermaid
flowchart LR
  Client["Client (Web UI, CLI, automation)"] -->|HTTP| Keystone[Keystone API]
  Keystone -->|EF Core| SQLite[(SQLite)]
```

## 3) High-level building blocks

Modules and responsibilities:
- `src/Keystone.Api` - HTTP layer, middleware, endpoint mapping, auth, infrastructure.
- `src/Keystone.Core` - Entities, enums, and domain contracts.
- Data layer: `src/Keystone.Api/Data/AppDbContext.cs`, interceptors in `src/Keystone.Api/Data/Interceptors/`.
- Infrastructure: auth, security headers, idempotency, outbox, error handling.
- Tests: unit tests in `tests/Keystone.Tests.Unit`, integration tests in `tests/Keystone.Tests.Integration`.

Building blocks diagram (renderer-safe):
```mermaid
flowchart LR
  subgraph Keystone
    Api["Keystone.Api\nHTTP endpoints, middleware, auth, background services"]
    Core["Keystone.Core\nEntities and domain contracts"]
  end
  Api --> Core
  Api -->|EF Core| SQLite[(SQLite)]
```

## 4) Request lifecycle and middleware pipeline

Middleware order (see `src/Keystone.Api/Program.cs`):
- Serilog request logging (`UseSerilogRequestLogging`).
- Exception handling (`src/Keystone.Api/Infrastructure/Errors/ExceptionHandlingMiddleware.cs`).
- Swagger UI (Development only).
- HSTS (non-Development).
- HTTPS redirection.
- Security headers (`src/Keystone.Api/Infrastructure/Security/SecurityHeadersPolicy.cs`).
- Rate limiting (disabled in Test environment).
- Log enrichment (`src/Keystone.Api/Infrastructure/Logging/LogEnrichmentMiddleware.cs`).
- Authentication and authorization (fallback policy is secure by default).
- Idempotency middleware for annotated POST endpoints (`src/Keystone.Api/Infrastructure/Idempotency/IdempotencyMiddleware.cs`) keyed by `ActorId` (or empty for anonymous).
- Endpoint execution (feature folders).

Mermaid flowchart:
```mermaid
flowchart LR
  A[Client] --> B[Serilog Request Logging]
  B --> C[ExceptionHandlingMiddleware]
  C --> D{Environment == Development?}
  D -- Yes --> E[Swagger UI]
  D -- No --> F[HSTS]
  E --> G[HttpsRedirection]
  F --> G
  G --> H[SecurityHeaders]
  H --> I{Environment == Test?}
  I -- Yes --> J[Skip RateLimiter]
  I -- No --> K[RateLimiter]
  J --> L[LogEnrichment]
  K --> L
  L --> M[Authentication]
  M --> N[Authorization]
  N --> O[Idempotency]
  O --> P[Endpoint]
  P --> Q[AppDbContext]
  Q --> R[(SQLite)]
  R --> S[Response]
```

## 5) Authentication and authorization architecture

Auth methods are mutually exclusive per request:
- If `XApiKey` header exists, API key auth is used.
- Otherwise JWT bearer auth is used.
- If both are present, API key wins (see scheme selector in `src/Keystone.Api/Program.cs`).

Claims model:
- JWT claims are created in `src/Keystone.Api/Infrastructure/Auth/Jwt/JwtTokenService.cs`.
- API key claims are created in `src/Keystone.Api/Infrastructure/Auth/ApiKey/ApiKeyAuthenticationHandler.cs`.
- Canonical mapping is in `src/Keystone.Api/Infrastructure/Auth/CurrentUserAccessor.cs`.

Authorization:
- Fallback policy requires authentication by default.
- `OrgAdminOrOwner` policy enforces Owner/Admin role.
- 401/403 responses are shaped as JSON via `src/Keystone.Api/Infrastructure/Security/ApiAuthorizationMiddlewareResultHandler.cs`.

Mermaid flowchart:
```mermaid
flowchart LR
  A[Request] --> B{XApiKey header?}
  B -- Yes --> C[ApiKeyAuthenticationHandler]
  B -- No --> D[JwtBearer]
  C --> E[Authorization Policies]
  D --> E
  E --> F{Authorized?}
  F -- Yes --> G[Endpoint]
  F -- No --> H[401 or 403 JSON]
```

## 6) Error handling and Result pattern

Error envelope:
- `src/Keystone.Api/Infrastructure/Errors/ApiErrorResponse.cs`

Unhandled exceptions:
- Caught and mapped by `src/Keystone.Api/Infrastructure/Errors/ExceptionHandlingMiddleware.cs`.

Validation errors:
- FluentValidation with auto-validation (see validators in `src/Keystone.Api/Features/**/**Validator.cs`).
- Errors mapped to `ApiErrorResponse` with field-level errors.

Result mapping:
- `src/Keystone.Api/Infrastructure/Results/ResultHttpMapper.cs` maps `Result<T>` to typed HTTP responses.

Common error codes in the repo:
- `InvalidInviteToken`
- `InviteExpired`
- `InviteAlreadyAccepted`
- `IdempotencyKeyReuse`

## 7) Data model overview

Key entities and relationships:
- User <-> Organization via Membership
- Invite -> Organization
- Project -> Organization
- TaskItem -> Project
- Label -> Organization
- TaskLabel joins TaskItem and Label
- Comment -> TaskItem
- AttachmentMeta -> TaskItem
- ApiKey -> Organization
- AuditEvent, OutboxEvent, IdempotencyRecord are standalone

Soft delete is applied to entities implementing `ISoftDeletable` with global query filters in `src/Keystone.Api/Data/AppDbContext.cs`.

Constraints and indexes (explicit):
- `TaskLabel` composite key: `TaskId` + `LabelId` (`src/Keystone.Api/Data/AppDbContext.cs`).
- Idempotency uniqueness: `(UserId, Key)` unique index (`src/Keystone.Api/Data/AppDbContext.cs`).

Mermaid ER diagram:
```mermaid
erDiagram
  User ||--o{ Membership : has
  Organization ||--o{ Membership : has
  Organization ||--o{ Invite : has
  Organization ||--o{ Project : has
  Project ||--o{ TaskItem : has
  Organization ||--o{ Label : has
  TaskItem ||--o{ TaskLabel : has
  Label ||--o{ TaskLabel : has
  TaskItem ||--o{ Comment : has
  TaskItem ||--o{ AttachmentMeta : has
  Organization ||--o{ ApiKey : has
```

## 8) Cross-cutting reliability patterns

Idempotency
- Problem: prevent duplicate POST side effects on retries.
- Where: `src/Keystone.Api/Infrastructure/Idempotency/IdempotencyMiddleware.cs`, `src/Keystone.Core/Entities/IdempotencyRecord.cs`.
- Behavior: replay same response for same request hash; conflict yields `IdempotencyKeyReuse`.
- Tests: invite and create tests in `tests/Keystone.Tests.Integration/Features/InvitesTests.cs`.

Auditing
- Problem: security-sensitive audit trail.
- Where: `src/Keystone.Api/Data/Interceptors/AuditSaveChangesInterceptor.cs`.
- Behavior: semantic invite actions (InviteCreated/InviteAccepted), metadata for sensitive flows.

Outbox
- Problem: reliable event emission after DB changes.
- Where: `src/Keystone.Api/Data/Interceptors/OutboxSaveChangesInterceptor.cs`, `src/Keystone.Api/Infrastructure/Background/OutboxProcessor.cs`.
- Behavior: events written during SaveChanges; hosted service processes events.
- Tests: outbox processing in `tests/Keystone.Tests.Integration/Features/InvitesTests.cs`.

Soft delete
- Problem: keep historical data while hiding deleted rows.
- Where: `src/Keystone.Core/Abstractions/ISoftDeletable.cs`, `src/Keystone.Api/Data/AppDbContext.cs`.

Rate limiting
- Problem: protect auth endpoints from abuse.
- Where: `src/Keystone.Api/Program.cs`.
- Test environment: rate limiting disabled when environment is Test.

Observability
- Logs: `src/Keystone.Api/Program.cs`, `src/Keystone.Api/Infrastructure/Logging/LogEnrichmentMiddleware.cs`.
- Metrics: `src/Keystone.Api/Infrastructure/Telemetry/KeystoneMetrics.cs`, `/metrics` in `src/Keystone.Api/Program.cs`.
- Audits: `src/Keystone.Core/Entities/AuditEvent.cs`.

## 9) Feature deep dives (examples)

Invites (accept flow)
- Endpoint: `POST /api/invites/accept`
- Validation: `src/Keystone.Api/Features/Invites/Accept/AcceptInviteValidator.cs`
- Auth: anonymous
- Idempotency: supported via metadata
- Audit + outbox: invite accept event emitted on SaveChanges
- Tests: `tests/Keystone.Tests.Integration/Features/InvitesTests.cs`

API keys (create)
- Endpoint: `POST /api/orgs/{orgId:guid}/apikeys`
- Validation: `src/Keystone.Api/Features/ApiKeys/Create/CreateApiKeyValidator.cs`
- Auth: `UserOnly` + `OrgAdminOrOwner`
- Outbox: ApiKeyCreated emitted on SaveChanges
- Tests: coverage in integration suite

Invite state machine:
```mermaid
stateDiagram-v2
  [*] --> Created : Create
  Created --> Accepted : Accept success
  Created --> Expired : ExpiresAt reached
  Created --> Created : Accept invalid token / InvalidInviteToken
  Accepted --> Accepted : Accept already accepted / InviteAlreadyAccepted
```

Invite accept sequence (audit + outbox):
```mermaid
sequenceDiagram
  participant Client
  participant API as AcceptInviteEndpoint
  participant DB as AppDbContext
  participant Audit as AuditSaveChangesInterceptor
  participant Outbox as OutboxSaveChangesInterceptor
  participant Proc as OutboxProcessor

  Client->>API: POST /api/invites/accept
  API->>DB: Load invite by token hash
  API->>DB: Create user + membership, set AcceptedAt
  DB-->>Audit: SaveChanges (InviteAccepted)
  DB-->>Outbox: SaveChanges (InviteAccepted event)
  DB-->>API: Commit
  API-->>Client: 200 OK (AcceptInviteResponse)
  Proc->>DB: ProcessOnceAsync marks ProcessedAt
```

## 10) Testing architecture

- Unit tests validate validators and small domain rules.
- Integration tests run full pipeline using `WebApplicationFactory` and a SQLite file DB.
- Test host configuration: `tests/Keystone.Tests.Integration/Infrastructure/ApiFactory.cs`.
- Deterministic outbox processing: `IOutboxProcessor.ProcessOnceAsync` used in integration tests.
- Invite coverage includes: create/list, idempotency replay + conflict, invalid token, expired, already accepted, outbox processed, and member role 403 (`tests/Keystone.Tests.Integration/Features/InvitesTests.cs`).

## 11) Configuration and environments

AppSettings are in `src/Keystone.Api/appsettings.json`:
- JWT issuer, audience, signing key, token lifetime.
- Outbox batch size and interval.
- Rate limiting settings.

Environment-specific config:
- EF SQL logging in Development: `src/Keystone.Api/appsettings.Development.json`.
- Rate limiting disabled in Test environment (`src/Keystone.Api/Program.cs`).

## 12) Extension guide

Add a new feature safely:
1) Create a feature folder under `src/Keystone.Api/Features/<FeatureName>/...`
2) Add endpoint, DTOs, and validator.
3) Use `Result<T>` and `ResultHttpMapper` for responses.
4) Add idempotency metadata for create endpoints.
5) Add auditing/outbox if the change is security-sensitive or event-worthy.
6) Add integration tests in `tests/Keystone.Tests.Integration`.

## 13) Operational notes

- Docker assets live in `docker/`.
- CI runs restore/build/test in `.github/workflows/ci.yml`.
- Production hardening checklist:
  - Lock down `/metrics` behind auth or network controls.
  - Rotate API keys and JWT signing key.
  - Configure CSP based on your UI needs.
  - Plan a migration strategy if moving beyond SQLite.
