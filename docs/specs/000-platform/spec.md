# 000 Platform foundation

## Overview

The platform foundation is the shared skeleton every QuickBite feature sits on: the solution layout and
layer boundaries, the request pipeline (validation, error mapping, logging), generic paging, the
persistence plumbing (PostgreSQL, migrations, sample data) and the test and delivery tooling that lets
the project run from a fresh clone on any machine. It has no user story of its own. It implements the
assignment's non-functional requirements and the rules that apply to every story (money, paging, error
outcomes).

## Changelog

| Version | Date       | Status  | Summary                                                                        | Plan                                                                                                  |
| ------- | ---------- | ------- | ------------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------- |
| v1      | 2026-12-19 | shipped | Solution skeleton, error handling, paging, persistence, seed data, tests, CI   | [2026-12-19T1300--01-solution-foundation](../../plans/000-platform/2026-12-19T1300--01-solution-foundation.md) |
| v2      | 2026-12-21 | shipped | Sample orders; Swagger UI; React web app in `web/`; database settings in `.env` | — |

## Business Scope

- **Problem.** Four feature areas (restaurants, menu, customers, orders) need the same behaviour for
  errors, lists, money and logging. Without a shared foundation each feature would invent its own and
  clients would see inconsistent responses.
- **Stakeholders.** API clients acting for the platform admin, restaurant managers and customers; the
  reviewer who evaluates the capstone from a fresh clone; whoever maintains the code afterwards.
- **Success looks like.** On any machine with the .NET 10 SDK and Docker, someone can clone the repo,
  start PostgreSQL with one command, start the API with sample data already loaded, and run every test
  green with the coverage gate passing.

## Out of Scope

- Login, authentication and authorisation, online payment, delivery tracking, notifications, ratings,
  any user interface (excluded by the assignment).
- Caching, rate limiting, API versioning, multi-tenancy.
- Shipping logs or metrics to an external backend. Logs go to the console in structured form.

## Functional Requirements

1. The system shall reject an invalid request with `400 Bad Request` and an RFC 7807 problem details body
   that lists every invalid field with a readable message.
2. The system shall map "not found" failures to `404`, conflicts with current state to `409`, business
   rule violations to `422` and every other exception to `500`, through one global exception handler.
3. The system shall never put exception messages or stack traces in a `500` response body.
4. The system shall return every list as one page holding the items, the page number, the page size,
   the total number of matching items and the total number of pages.
5. The system shall default the page number to 1 and the page size to 20, and reject a page number below
   1 or a page size outside 1 to 100 with `400`.
6. The system shall return an empty page, with correct totals, when the requested page is past the last
   page.
7. The system shall store and return every money amount in INR with exactly two decimal places.
8. The system shall record every timestamp in UTC and return it in ISO 8601 format.
9. The system shall read and write enum values as their names (for example `MainCourse`) and reject
   numeric enum values.
10. The system shall apply pending database migrations at startup when configured to.
11. The system shall load sample restaurants, dishes and customers into an empty database at startup when
    configured to, and never duplicate them on later starts.
12. The system shall write a structured log entry, using a message template, for every unexpected error.
13. The system shall expose a health endpoint that reports whether the database is reachable.
14. The system shall publish an OpenAPI document and an interactive API reference when enabled in
    configuration.

## Design Goals

### Ranked goals

1. **DG-001 Correct financial records.** Business rules live in the domain model, so no caller can create
   an order that breaks an invariant or changes after it is placed.
2. **DG-002 Explainable design.** Every structural choice can be justified in a 15-minute walkthrough;
   plain, explicit code beats clever abstractions and extra libraries.
3. **DG-003 Reproducible anywhere.** A fresh clone on Windows, macOS or Linux runs and passes its tests with
   only the .NET SDK and Docker installed.
4. **DG-004 Tested behaviour.** 100% line and branch coverage of hand-written code, business rules tested at
   unit level, every story tested over HTTP against a real PostgreSQL.
5. **DG-005 Efficient enough.** No N+1 queries, paged lists, indexes on the hot lookups; nothing tuned beyond
   what the stated scale needs.

### Trade-offs accepted

- DG-001 costs duplication: request validators (friendly `400` messages) and domain guards (invariants)
  check some of the same limits. Shared constants on the domain types keep them in step.
- DG-002 costs more lines: hand-written handler interfaces instead of MediatR, hand-written mapping
  instead of AutoMapper.
- DG-003 makes integration tests slower, because each test run starts a PostgreSQL container.
- DG-004 means every branch needs a test. Generated EF Core migration code is excluded from the gate because
  it is tool output, not hand-written logic.
- DG-005 means no caching; counts are computed on every request.

### Non-goals

- High throughput or horizontal scaling.
- Backward-compatible API versioning.
- Localised error messages.

### Decision heuristics

- If a rule can be decided from the request alone, it is a validator rule and returns `400`. If it needs
  stored data, it belongs in the domain or the handler and returns `404`, `409` or `422`.
- New behaviour on an aggregate goes into a method on that aggregate. Handlers only orchestrate: load,
  call the domain, save, log.
- Reads never load aggregates. Query handlers project straight to DTOs.
- Every list endpoint uses `PagedResult<T>` and `ToPagedResultAsync`. No hand-rolled paging.
- No new NuGet package unless it removes a meaningful amount of code and has a permissive licence (MIT,
  Apache 2.0, BSD).
- When a status code is in doubt, follow the assignment's error table and note it in the README.

### Fitness signals

- CI is green on every push to `main`, coverage report at 100% line and branch.
- The README's fresh-clone steps work on a second machine without extra setup.
- The order details endpoint runs exactly one SQL query (asserted in an integration test).

## Constraints

- .NET 10 (LTS), ASP.NET Core with controllers, EF Core 10 with the Npgsql provider, PostgreSQL 17 in
  Docker.
- One global exception handler implementing `IExceptionHandler`; no try/catch in controllers.
- A generic `PagedResult<T>` and a generic `IQueryable<T>` paging extension used by all list endpoints.
- Structured logging with `ILogger<T>` message templates for order placed, status changed and unexpected
  errors.
- Fresh-clone rule: Docker for PostgreSQL, migrations applied automatically, sample data loaded.
- Sprint 2 changes upgrade the existing database through new migrations; it is never recreated.
- Permissively licensed packages only. Commercially licensed versions are excluded: MediatR 13+,
  FluentAssertions 8+, AutoMapper 15+.
- Submission deadline 25 December 2026.

## Decision Records

**DR-001 Four projects in Clean Architecture layers.** `Domain`, `Application`, `Infrastructure`, `Api`.
Project references enforce the dependency rule at compile time: Domain references nothing, Application
references Domain, Infrastructure references Application, Api references Application and Infrastructure
(only to wire up DI). Rejected: one project with folders (boundaries by convention only); vertical slice
architecture (a good fit too, but further from what the course covered).

**DR-002 Hand-written CQRS.** Each use case is a command or query record plus a handler implementing
`ICommandHandler<TCommand, TResult>` or `IQueryHandler<TQuery, TResult>`. Validation runs in a decorator
around every handler. Rejected: MediatR (licence key needed from v13; hides the call flow from a reader);
one application service per aggregate (mixes reads and writes and grows large).

**DR-003 Query handlers live in Infrastructure.** Application defines query records, their validators and the
DTOs they return. Infrastructure implements the handlers with EF Core projections. Writes go through the
domain model via repositories; reads skip it, because reads enforce no invariants. This keeps Application
free of any EF Core reference. Rejected: an `IApplicationDbContext` in Application (couples Application to
EF Core); reading through repositories (loads whole aggregates and invites N+1 queries).

**DR-004 Exceptions for failure, mapped in one place.** Domain exceptions derive from `DomainException`, with
`ConflictException` (409) and `BusinessRuleViolationException` (422) as categories. Application adds
`NotFoundException` (404) and uses FluentValidation's `ValidationException` (400). `GlobalExceptionHandler`
turns each into problem details. Rejected: a `Result<T>` type (the assignment asks for exception mapping
through `IExceptionHandler`, and Result adds plumbing to every call site).

**DR-005 FluentValidation for request rules.** Validators live next to their command or query in
Application. Rejected: DataAnnotations (awkward for collection rules such as "no dish twice" and puts
validation on API types).

**DR-006 Guid v7 identifiers, created in the domain.** Aggregates create their own id with
`Guid.CreateVersion7()`, so an aggregate is complete before it is saved and ids sort by creation time (good
for index locality). Rejected: database identity integers (need a round trip for the id; guessable and
leak volumes); strongly typed ids (extra converters and binding for little gain at this size; listed as a
possible improvement).

**DR-007 Money as a value object over `decimal`.** `Money` rounds to two decimal places
(`MidpointRounding.AwayFromZero`), cannot be negative, and supports the few operations pricing needs
(add, multiply by quantity, compare). Columns are `numeric(10,2)` for prices and `numeric(12,2)` for order
amounts. Rejected: `double` (binary rounding errors); integer paise (less readable, and the brief talks
in rupees with two decimals).

**DR-008 Time comes from `TimeProvider`.** Handlers take the current time from the injected .NET
`TimeProvider` and pass it into domain methods. Tests use `FakeTimeProvider` for exact timestamps.
Rejected: calling `DateTime.UtcNow` inside the domain (untestable).

**DR-009 Real PostgreSQL in tests.** Integration tests start PostgreSQL with Testcontainers and reset data
between tests with Respawn. Rejected: EF Core InMemory or SQLite (different SQL behaviour for case,
numeric types and constraints hides real bugs).

**DR-010 Migrate and seed at startup, behind configuration flags.** `Database:ApplyMigrationsOnStartup`
and `Database:SeedSampleData` are on for Development and Docker, off by default. Rejected: requiring
`dotnet ef database update` (breaks the fresh-clone rule and needs an extra tool). In a real production
setup migrations would run as a deployment step.

**DR-011 snake_case database names.** `EFCore.NamingConventions` maps `JoinedAt` to `joined_at` and so on,
the usual PostgreSQL style. Rejected: EF Core's default PascalCase names, which must be double-quoted in
every hand-written SQL query.

**DR-012 Controllers instead of minimal APIs.** The assignment talks about controllers, `[ApiController]`
returns `400` automatically for malformed JSON, and attribute routing keeps each feature's endpoints in one
class.

**DR-013 Coverage gate over both test projects.** Coverlet collects coverage from the unit and integration
test runs; ReportGenerator merges them and fails the run below 100% line or branch coverage. Generated
migrations are excluded.

## Technical Design

### Solution layout

```text
QuickBite/
  .github/workflows/ci.yml
  docs/specs/  docs/plans/
  src/
    QuickBite.Domain/            entities, value objects, domain exceptions, repository interfaces
      Common/  Restaurants/  Dishes/  Customers/  Orders/
    QuickBite.Application/       commands, queries, validators, DTOs, handler interfaces
      Common/  Restaurants/  Dishes/  Customers/  Orders/
    QuickBite.Infrastructure/    EF Core DbContext, configurations, repositories, query handlers, migrations, seeding
      Persistence/  Restaurants/  Dishes/  Customers/  Orders/
    QuickBite.Api/               controllers, request models, exception handler, Program.cs, QuickBite.Api.http
      Common/  Restaurants/  Dishes/  Customers/  Orders/
  tests/
    QuickBite.UnitTests/         domain, validators, command handlers, exception handler
    QuickBite.IntegrationTests/  HTTP tests per story against PostgreSQL (WebApplicationFactory + Testcontainers)
  docker-compose.yml  Dockerfile  global.json  Directory.Build.props  Directory.Packages.props  QuickBite.slnx
```

Feature folders mirror the spec folders without the number: `002-menu` maps to `Dishes/` because the
aggregate is `Dish`. This spec (`000-platform`) maps to the `Common/` and `Persistence/` folders.

### Dependencies between projects

```mermaid
flowchart LR
  Api --> Application
  Api --> Infrastructure
  Infrastructure --> Application
  Application --> Domain
  UnitTests --> Api
  UnitTests --> Application
  IntegrationTests --> Api
```

### Request pipeline

```mermaid
sequenceDiagram
  participant C as Client
  participant Ctl as Controller
  participant V as ValidationDecorator
  participant H as Handler
  participant D as Domain / DbContext
  participant X as GlobalExceptionHandler
  C->>Ctl: HTTP request
  Ctl->>V: HandleAsync(command or query)
  V->>V: run IValidator<T> (throws ValidationException)
  V->>H: HandleAsync
  H->>D: load, call domain, save / project
  H-->>Ctl: DTO
  Ctl-->>C: 200 / 201
  Note over V,X: any exception bubbles up to GlobalExceptionHandler
  X-->>C: problem details 400 / 404 / 409 / 422 / 500
```

### Shared building blocks

| Type | Project | Purpose |
| --- | --- | --- |
| `Entity` | Domain/Common | Base class with `Guid Id`; equality by id |
| `Money` | Domain/Common | INR amount, two decimals, non-negative; `+`, `* int`, `<`, `>=` |
| `DomainException` | Domain/Common | Abstract base for rule failures raised by the domain; optional `Extensions` dictionary is copied into the problem details body |
| `DomainValidationException` | Domain/Common | An invariant guard failed (maps to 400; normally caught earlier by a validator) |
| `ConflictException` | Domain/Common | Abstract category: request conflicts with current state (409) |
| `BusinessRuleViolationException` | Domain/Common | Abstract category: well-formed request blocked by a rule (422) |
| `ICommandHandler<TCommand, TResult>` | Application/Common | Command side contract |
| `IQueryHandler<TQuery, TResult>` | Application/Common | Query side contract |
| `ValidationCommandHandlerDecorator`, `ValidationQueryHandlerDecorator` | Application/Common | Run all validators for the request before the handler |
| `NotFoundException` | Application/Common | Requested resource does not exist (404) |
| `IUnitOfWork` | Application/Common | `SaveChangesAsync`; implemented by the DbContext |
| `PagedResult<T>` | Application/Common | Page of items plus totals |
| `IPagedQuery`, `PagedQueryValidator<T>` | Application/Common | Shared paging properties and rules |
| `SortDirection` | Application/Common | `Asc` / `Desc`, parsed case-insensitively by validators and handlers |
| `QueryableExtensions.ToPagedResultAsync<T>` | Infrastructure/Persistence | Generic `IQueryable<T>` paging (count + skip/take) |
| `QuickBiteDbContext` | Infrastructure/Persistence | EF Core context; translates PostgreSQL errors to domain exceptions |
| `DatabaseInitializer`, `SampleDataSeeder` | Infrastructure/Persistence | Startup migration and sample data |
| `GlobalExceptionHandler` | Api/Common | The single `IExceptionHandler` |

### Paging contract

Query string: `page` (default 1, min 1), `pageSize` (default 20, 1 to 100). The source query must already be
ordered; every list orders by its sort key and then by `id` so pages are stable.

```json
{
  "items": [ ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 42,
  "totalPages": 3
}
```

`totalPages` is `ceil(totalCount / pageSize)` and is `0` when there are no items.

### Error responses

All errors use `application/problem+json`. `type` is the RFC section link for the status; `traceId` is
always present.

| Exception | Status | Body extras |
| --- | --- | --- |
| `ValidationException` (FluentValidation), `DomainValidationException`, model binding failure | 400 | `errors`: field to messages |
| `NotFoundException` | 404 | `detail` names the resource and id |
| `ConflictException` subtypes | 409 | `detail` says why (for example the current order status) |
| `BusinessRuleViolationException` subtypes | 422 | `detail`; subtypes may add data (order placement adds `problemDishes`) |
| anything else | 500 | generic `title` only; exception logged with its stack trace |

Example `400`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Name": ["Name is required."] },
  "traceId": "00-..."
}
```

### Serialization

- `JsonStringEnumConverter` registered globally with integer values disallowed.
- camelCase property names (ASP.NET Core default).
- `decimal` keeps its scale, so `360.00` is returned as `360.00`.

### Persistence

- `QuickBiteDbContext` applies every `IEntityTypeConfiguration<T>` in the Infrastructure assembly. Each
  configuration sits in its feature folder (for example `Infrastructure/Orders/OrderConfiguration.cs`).
- Migrations live in `Infrastructure/Persistence/Migrations`, one per feature change, named after what
  they add (`AddRestaurants`, `AddDishes`, and so on).
- All foreign keys use `ON DELETE RESTRICT`. There are no delete endpoints, and even a manual delete of a
  restaurant, customer or dish that has orders is refused by the database (business constraint: order
  history is permanent).
- `QuickBiteDbContext.SaveChangesAsync` translates a PostgreSQL unique violation on the customer email index
  into `DuplicateEmailException` and an optimistic concurrency failure into `ConcurrencyConflictException`
  (both 409).

### Configuration

| Key | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings:QuickBite` | localhost, db `quickbite` | PostgreSQL connection |
| `Database:ApplyMigrationsOnStartup` | `false` (`true` in Development and Docker) | DR-010 |
| `Database:SeedSampleData` | `false` (`true` in Development and Docker) | DR-010 |
| `OpenApi:Enabled` | `false` (`true` in Development) | FR-14 |
| `DeliveryFee:Fee` / `DeliveryFee:FreeDeliveryThreshold` | `40.00` / `500.00` | owned by spec 004 |

### Logging

Log messages are declared with the `[LoggerMessage]` source generator: compile-time checked templates and no
boxing. Event id ranges: 1000s platform, 4000s orders.

| Event | Level | Template |
| --- | --- | --- |
| 1000 UnexpectedError | Error | `Unhandled exception while processing {Method} {Path}` |

### Sample data

Loaded through the domain factories so it passes the same invariants as real requests:

- 6 restaurants in Bengaluru, Mumbai and Delhi; 4 open and 2 closed.
- 4 to 6 dishes each across all four categories, one unavailable dish per restaurant, prices chosen so
  orders on both sides of the ₹500 free delivery threshold are easy to build.
- 3 customers.
- 4 orders (v2), one each Delivered, Cancelled (with a reason), Preparing and Placed, placed with the
  configured delivery fee and moved on through `Order.AdvanceTo` and `Order.Cancel`. Two are at Saffron
  Table, so its incoming-orders list shows a queue.

The `.http` file creates its own restaurant, dishes and customer at the start and captures their ids from
responses, so it does not depend on the sample data ids.

### Run and delivery

- `docker-compose.yml`: `db` (postgres:17-alpine, named volume, health check) and `api` (built from the
  `Dockerfile`, waits for `db` to be healthy). `docker compose up -d db` plus `dotnet run` for development;
  `docker compose up --build` for everything in containers.
- `global.json` pins SDK 10.0.x with `rollForward: latestFeature`.
- `Directory.Build.props`: `net10.0`, nullable enabled, implicit usings, warnings as errors.
- `Directory.Packages.props`: central package version management.
- GitHub Actions: restore, build, unit tests, integration tests (Docker is available on `ubuntu-latest`),
  coverage merge and gate, report uploaded as an artifact.

### Unit tests (`tests/QuickBite.UnitTests/Common/`)

- `Money`: rounding, negative rejected, arithmetic, comparison, equality.
- `Entity`: equality by id.
- Validation decorators: validators run, failures aggregated into one `ValidationException`, handler not
  called on failure, handler called when valid or when no validator is registered.
- `PagedQueryValidator`: page and page size limits.
- `GlobalExceptionHandler`: each exception type maps to its status and body; `500` hides the message and
  logs the exception.

### Integration tests (`tests/QuickBite.IntegrationTests/Common/`)

- `ToPagedResultAsync`: totals, last partial page, page past the end, empty source.
- Malformed JSON and numeric enum values return `400`.
- Health endpoint returns healthy.
- OpenAPI document is served when enabled.
- Startup with both database flags on migrates an empty database and seeds it once; a second start adds
  nothing.
- `QuickBiteDbContext` exception translation (unique email violation, concurrency conflict).
