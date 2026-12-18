# AcudeMonitor

![CI](https://github.com/Hernandessn/AcudeMonitor/actions/workflows/ci.yml/badge.svg)

.NET backend for mapping the bathymetry, volume and water quality indicators of a
reservoir, based on surveys made by an autonomous boat (simulated for now).

## Problem

Knowing the lakebed relief and tracking silting and water quality is expensive with a
crewed boat and professional equipment. A small, cheap boat repeating the survey over
time would make it accessible.

## Status

In development. Domain, Application, Infrastructure (persistence) and the HTTP API
(write and read sides) are done and tested. Hardware is paused: software comes first,
using simulated data.

## Architecture

Clean Architecture:

- **Domain**: entities and value objects (`Reservoir`, `Survey`, `Measurement`, `Coordinate`, `Depth`).
- **Application**: CQRS with MediatR and FluentValidation.
- **Infrastructure**: EF Core + MySQL (Oracle `MySql.EntityFrameworkCore` provider).
- **Api**: ASP.NET Core controllers, JWT authentication, role-based authorization,
  ProblemDetails error mapping, OpenAPI (Development only).
- **Mcp, Simulator**: planned.

Infrastructure references only Application. Domain and Application have no EF Core packages.

## Running locally

### Database

```powershell
Copy-Item .env.example .env   # then edit the values
docker compose up -d
docker compose ps             # wait for "healthy"
```

The MySQL image is pinned (`mysql:8.4.13`) in `docker-compose.yml` and must stay in
sync with `MySqlFixture.cs`. Never use `latest`. `.env` is ignored by Git; never commit it.

The compose file publishes the database only on `127.0.0.1` (IPv4), on the host port
`MYSQL_HOST_PORT` (default `3306`). Use `127.0.0.1`, not `localhost`, in the connection
string, and use the same port.

If another MySQL service already uses port 3306 (for example a local Windows service),
do not stop it: set `MYSQL_HOST_PORT=3307` in `.env`, run `docker compose up -d` again
and use that port in the connection string.

**Never run `docker compose down -v`**: it deletes the volume that holds the data.

### API configuration

The API refuses to start if its security settings are missing or weak. Secrets are not
stored in the repository; use [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)
in development:

```powershell
$api = ".\src\AcudeMonitor.Api"
function NewSecret { [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) }

# Port must match MYSQL_HOST_PORT
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=...;User=...;Password=..." --project $api
dotnet user-secrets set "Jwt:Key" (NewSecret) --project $api
dotnet user-secrets set "Authentication:Admin:Username" "<admin user name>" --project $api
dotnet user-secrets set "Authentication:Admin:Secret" (NewSecret) --project $api
dotnet user-secrets set "Authentication:Device:Username" "<device user name>" --project $api
dotnet user-secrets set "Authentication:Device:Secret" (NewSecret) --project $api
```

| Key | Rule |
|---|---|
| `Jwt:Key` | Base64 string that decodes to at least 32 bytes |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationInMinutes` | Required (`appsettings.json` has the development values) |
| `Authentication:Admin` / `Authentication:Device` | Username and secret (at least 32 bytes each); usernames must differ (case-insensitive) |

### Run

```powershell
dotnet run --project .\src\AcudeMonitor.Api
```

The API listens on `http://localhost:5260` in the `Development` profile. In
`Development` only, the OpenAPI document is at `/openapi/v1.json` and the Scalar UI at
`/scalar/v1`. Both are disabled in any other environment.

### Migrations

The design-time factory reads the connection string from the environment. Set it only
for the current session and remove it afterwards:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=127.0.0.1;Port=3306;Database=...;User=...;Password=..."
dotnet ef database update `
  --project .\src\AcudeMonitor.Infrastructure\AcudeMonitor.Infrastructure.csproj `
  --startup-project .\src\AcudeMonitor.Infrastructure\AcudeMonitor.Infrastructure.csproj
Remove-Item Env:\ConnectionStrings__DefaultConnection
```

## API

Every endpoint requires a JWT, except `POST /api/auth/token` and `GET /health`.

| Method and route | Roles | Success |
|---|---|---|
| `POST /api/auth/token` | anonymous | `200` with `token` and `expirationInSeconds` |
| `GET /health` | anonymous | `200` |
| `POST /api/reservoirs` | `admin` | `201` |
| `GET /api/reservoirs/{id}` | `admin` | `200` with the reservoir and its outline |
| `POST /api/surveys` | `admin` | `201` |
| `GET /api/surveys/{id}` | `admin` | `200` with status, dates and `measurementCount` |
| `POST /api/surveys/{id}/measurements` | `admin`, `device` | `200` with `accepted` and `alreadyExisted` |
| `GET /api/surveys/{id}/measurements` | `admin` | `200` with `items` and `nextCursor` (paginated) |
| `POST /api/surveys/{id}/complete` | `admin` | `200` |

Roles:

- `admin` creates reservoirs, starts and completes surveys, and reads everything.
- `device` (the boat) can only send measurements. It cannot read.
- There is no read-only role yet. A `viewer` role is planned together with the dashboard.

Every action declares its own authorization policy. There is no class-level policy that
actions could silently inherit.

Login:

```powershell
$body = @{ username = "<user>"; secret = "<secret>" } | ConvertTo-Json
$token = (Invoke-RestMethod http://localhost:5260/api/auth/token -Method Post `
  -ContentType "application/json" -Body $body).token
```

Send the token as `Authorization: Bearer <token>`. Tokens last 15 minutes (development
setting). Only HS256 is accepted.

### Request bodies

```json
// POST /api/reservoirs  (at least 3 outline points)
{ "name": "...", "outline": [ { "latitude": -5.09, "longitude": -42.80 } ], "notes": "..." }

// POST /api/surveys
{ "reservoirId": "<guid>", "startedAt": "2026-12-01T12:00:00Z", "equipment": "...", "observations": "..." }

// POST /api/surveys/{id}/measurements  (1 to 1000 items; ids are generated by the client)
{ "measurements": [ { "id": "<guid>", "latitude": -5.09, "longitude": -42.80,
  "depthMeters": 5, "temperatureC": 28, "turbidityNtu": 12, "measuredAt": "2026-12-01T12:10:00Z" } ] }

// POST /api/surveys/{id}/complete
{ "completedAt": "2026-12-01T13:00:00Z" }
```

### Reading measurements

```
GET /api/surveys/{id}/measurements?pageSize=100&cursor=<nextCursor>
```

- `pageSize` is between 1 and 1000 (default 100).
- Items are ordered by `(measuredAt, id)`, ascending.
- The response has `items` and `nextCursor`. To get the next page, send `nextCursor` as
  `cursor`. When there are no more items, `nextCursor` is absent or null.
- The cursor is opaque and versioned. Clients must not build or parse it. A malformed
  cursor returns `400`.
- A survey that does not exist returns `404` (not an empty `200`).

### Semantics

- `completedAt` is the moment the boat finished collecting, not when the server received
  the request. It comes from the client. It may be at most 5 minutes in the future and
  cannot be earlier than the last measurement.
- A survey cannot be completed without measurements.
- `Location` headers on `201` responses point to `/api/reservoirs/{id}` and
  `/api/surveys/{id}` and can be used with `GET`. The URL is absolute and built from the
  request host (see Known limitations).
- Sending the same batch again is safe: the response lists those ids in `alreadyExisted`.
- Sending the same batch concurrently returns `200` or `409`, never `500`, and never
  duplicates data. On `409`, resend the batch.
- `status` is serialized as a string (`InProgress`, `Completed`).

### Errors

Errors use ProblemDetails. `title` is a stable English label; `detail` and field
messages are in Portuguese. Field keys in `errors` are camelCase (`measurements[0].latitude`,
`pageSize`, `cursor`).

| Status | When |
|---|---|
| `400` | Invalid or missing fields, malformed JSON, invalid `pageSize` or cursor, domain rule violated |
| `401` | Missing, expired or invalid token; wrong login (same body for unknown user and wrong secret) |
| `403` | Valid token with the wrong role |
| `404` | Reservoir or survey not found |
| `409` | Duplicate key conflict |
| `500` | Unexpected error: a generic message, never the exception text |

## Tests

```powershell
dotnet test --configuration Release
```

- Domain and Application tests are fast and need nothing else.
- Infrastructure and API tests are integration tests: they start a real MySQL with
  Testcontainers, so **Docker must be running**. SQLite or in-memory providers are not
  used on purpose, because they cannot prove key uniqueness, foreign key behavior or
  the ordering of the pagination query.
- API tests run the whole application in memory (`WebApplicationFactory`) in the
  `Testing` environment, with their own keys and credentials. They never touch the
  development database or User Secrets. They cover authentication and roles (including
  that `device` cannot read), the error format (including that internal details do not
  leak), idempotent ingestion, the concurrent same-batch case, the read endpoints, cursor
  pagination (no omissions or duplicates across pages, ties on `measuredAt`) and the
  `Location` headers.
- The SDK is pinned to 10.0 by `global.json`.

## Design decisions

### Idempotent measurement ingestion

The measurement `Id` is generated by the client. The boat may resend a batch until it
gets a confirmation, so the same batch can arrive more than once.

- `Survey` ignores ids it already has; the first content received for an id wins.
- The result reports `Accepted` and `AlreadyExisted`.
- Ids repeated inside one batch count as already existing.
- A batch sent after the survey is completed is rejected.

### Composite key

`Measurement` uses the primary key `(SurveyId, Id)`. The same measurement id may exist
in two different surveys, but never twice in the same survey. `SurveyId` is a shadow
property. Writes always go through `Survey`, which enforces the domain rules.

### Read side

Reads do not go through the `Survey` aggregate: loading every measurement just to show a
page would be O(n). `SurveyReadService` (Infrastructure) queries `Set<Measurement>()`
directly with `AsNoTracking()` and reads the shadow property with
`EF.Property<Guid>(m, "SurveyId")`. Nothing read this way is ever saved back.

Measurements use keyset pagination, not offset:

- The order is `(MeasuredAt, Id)` and the next page starts after the last row returned.
  Cost per page does not grow with the page number.
- The composite index `IX_Measurements_SurveyId_MeasuredAt_Id` on
  `(SurveyId, MeasuredAt, Id)` serves the query. `EXPLAIN` on a small data set showed
  an index range scan and no filesort; it must be checked again with realistic volume.
- The service fetches `pageSize + 1` rows to know whether there is a next page, and builds
  `nextCursor` from the last row actually returned. A last page that is exactly full
  has no `nextCursor`.
- The cursor is Base64-URL of `v1|<MeasuredAt>|<Id>`, with a maximum length. The version
  prefix lets the format change later without breaking the contract.

### Concurrency and retry

Two simultaneous requests can load the same survey before either one saves. Both then
try to insert the same ids, and the database rejects the second with MySQL error 1062.

1. `UnitOfWork` translates error 1062 into `DuplicateKeyException` (Application layer).
   Other database errors are rethrown unchanged.
2. `ReceiveMeasurementsCommandHandler` catches it, reloads the survey and decides again.
   The domain then reports the ids as `AlreadyExisted`.
3. It makes at most 3 attempts. If all fail, `DuplicateKeyException` propagates, the API
   answers `409`, and the client resends; a resend is idempotent.

This is covered by integration tests that force the race. Without the retry, they fail.

### Duplicate key handling

After a `DuplicateKeyException`, `UnitOfWork` clears the EF Core `ChangeTracker`.
Otherwise the failed measurements would stay in the `Added` state and be inserted again
on the next attempt. Tracked entities are detached, not deleted, and must be loaded
again when needed. Do not assume previously loaded entities are still tracked.

### Authentication

Two fixed identities (`admin`, `device`) come from configuration. Login compares SHA-256
hashes of the secrets in constant time. Unknown users go through the same comparison, so
the response does not reveal which part was wrong. The token carries `sub`, `role` and
`jti`, and is validated for issuer, audience, signature, lifetime and algorithm. A
fallback policy requires an authenticated user on every endpoint unless it is explicitly
marked anonymous. Authorization attributes combine as AND, they do not override each
other, so each action states its own policy.

### Persistence details

- Dates are stored as UTC in `datetime(6)`. MySQL does not keep the original offset, so
  the instant is preserved, not the offset.
- `Outline` and `Position` are stored as JSON. Reading them goes through the `Coordinate`
  constructor, so invalid data in the database fails on read with a `DomainException`.
- `Survey.Status` is stored as text (max 50).
- `Survey` → `Reservoir` uses `Restrict` (a reservoir with surveys cannot be deleted).
  `Survey` → `Measurement` uses `Cascade`.
- The Oracle provider does not take a server version in `UseMySQL`, so the MySQL version
  is pinned only in Docker and in the test fixture.

## Known limitations

- `SurveyRepository.GetByIdAsync` loads all measurements of the survey (`Include`).
  This is required for idempotency, but cost grows with survey size (O(n) per batch).
  Only the write side has this cost; reads use the read service.
- Only `admin` can read. There is no `viewer` role yet, and `device` cannot read.
- Reading a survey that is still in progress is not a snapshot. A measurement that
  arrives late, with a `measuredAt` earlier than the position a reader has already
  passed, is missed by that reader.
- `ThenBy(Id)` in the read query is not proven by the tests: the index already returns
  ties in `Id` order, so removing it does not fail any test. The tie-handling clause of
  the cursor itself is covered.
- Pagination assumes that MySQL `char(36)` ordering of lowercase Guids equals .NET
  `Guid.CompareTo`. This is verified by tests; a collation or provider change could
  break it.
- The `Location` header is an absolute URL built from the request host. Behind a reverse
  proxy it may point to the wrong host unless forwarded headers are configured.
- `UnitOfWork` references `MySql.Data` (the driver), which comes transitively through
  `MySql.EntityFrameworkCore`. A future provider version that changes driver will break
  the build.
- `Microsoft.Bcl.Cryptography` is pinned to 10.0.16 in the Api project to fix
  GHSA-jhxf-6qff-p2jg. Remove the pin when the transitive version is patched.
- The `Reservoir` name limit (100 characters) is enforced by the `CreateReservoir`
  validator and the database, not by the domain constructor.
- Authentication is meant for a small, fixed set of clients: no refresh tokens, no login
  rate limiting, and tokens cannot be revoked before they expire.
- Secrets are hashed with plain SHA-256, which is acceptable only because the credentials
  are long, random, fixed values from configuration. It is not suitable for user passwords.
- The JWT key is validated by size (at least 32 bytes), not by entropy.
- `Complete` and `ReceiveMeasurements` have no concurrency token. A batch that arrives at
  the same time as the completion can be accepted or rejected depending on timing.
- `AllowedHosts` is `*`, and `UseHttpsRedirection` needs a configured HTTPS port; behind
  a reverse proxy both must be reviewed.
- The OpenAPI schema of `SurveyStatus` lists the values but has no `"type": "string"`,
  which may affect generated typed clients.
- EF Core logs the collisions resolved by the retry as errors.
- Some 400 messages depend on the framework's validation text. API tests pin them, so a
  framework upgrade that changes the text will fail a test.

## Licenses

- **MediatR** is used under the Lucky Penny Community License (free below the revenue and
  funding limits in its FAQ). A license key is only required in production. Without one,
  the library logs a warning in every environment and keeps working. Before any
  production use, confirm that the project is eligible or replace the dispatcher.
- The Oracle `MySql.EntityFrameworkCore` provider is distributed under
  `GPL-2.0-only WITH Universal-FOSS-exception-1.0`. Review the terms before any
  commercial distribution.

## Roadmap

- [x] Domain + tests
- [x] Application (MediatR)
- [x] Infrastructure (EF Core + MySQL + Docker)
- [x] API (JWT, roles, errors, OpenAPI, integration tests, read endpoints)
- [ ] Simulator
- [ ] Volume and map
- [ ] React dashboard (with a read-only `viewer` role)
- [ ] MCP server and agent
- [ ] Real data (Arduino → API)

## Disclaimer

Water quality data from homemade sensors indicates trends and does not prove pollution.
The project speaks of "indicators" and compares them with official data.