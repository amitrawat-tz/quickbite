# Plan 01: Solution foundation

## Reference to Spec

**Spec:** [`docs/specs/000-platform/spec.md`](../../specs/000-platform/spec.md), v1
**Created:** 2026-12-19

## Checklist

- [x] .NET 10 SDK installed (`dotnet --version` prints 10.0.x).
- [x] Docker Desktop installed and running (`docker info` succeeds).
- [x] Open questions: none for this plan. Feature-specific questions are listed in each feature plan.
- [x] Changed during implementation (2026-12-19), recorded here so the plan matches the code:
  - Tests run on Microsoft.Testing.Platform. The .NET 10 SDK no longer runs xUnit v3 through VSTest, so
    `global.json` opts in with `"test": { "runner": "Microsoft.Testing.Platform" }`, coverage comes from
    `coverlet.MTP`, and `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` and `coverlet.collector` are gone.
  - One C# file-based app, `build/coverage.cs`, replaces `coverage.ps1`, `coverage.sh` and `coverlet.runsettings`.
    It runs the same on Windows, macOS and Linux with nothing but the SDK. ReportGenerator's free edition has
    no threshold setting, so the script reads `Summary.json`.
  - `Money` is mapped per entity as an EF Core complex type instead of a global value converter, so LINQ can
    filter and sort on `Price.Amount` in SQL. No `MoneyConverter.cs`.
  - `DbContext` exception translation moves to the plans that need it: duplicate email to plan 003,
    concurrency (`ConcurrencyConflictException`) to plan 004. Delivery fee settings move to plan 004.
  - `DomainException.Title` is abstract; each subclass states its own title. `DomainValidationException`
    exposes `Field`.
  - Paging defaults live in `IPagedQuery.cs`; sort parsing is a small `Sort` helper next to `SortDirection`.
  - `.editorconfig` turns off CA1707 for `tests/` (test names use `Method_Scenario_Result`) and marks EF Core
    migrations as generated code, so `AnalysisLevel latest-recommended` stays on for all production code.
  - The tool manifest is `dotnet-tools.json` at the repo root.
  - No `public partial class Program`: .NET 10 generates it for `WebApplicationFactory<Program>`.
  - The integration harness uses a settable `TestClock`. `FakeTimeProvider` cannot move backwards, and tests
    share one host, so the clock must reset before each test.
  - Seeder, paging and malformed-request integration tests arrived with plan 001, when there were entities to
    test them with (`BrowseRestaurantsTests`, `CreateRestaurantTests`, `DatabaseInitializerTests`).
- Depends on: nothing. Every feature plan depends on this one.
- Layers touched: all four `src/` projects, both `tests/` projects, repo root files, `.github/`.

## Technical Design

### Packages (versions pinned in `Directory.Packages.props`, latest stable at implementation time)

| Project | Packages |
| --- | --- |
| Domain | none |
| Application | FluentValidation, FluentValidation.DependencyInjectionExtensions, Scrutor, Microsoft.Extensions.Options, Microsoft.Extensions.Logging.Abstractions |
| Infrastructure | Npgsql.EntityFrameworkCore.PostgreSQL, EFCore.NamingConventions, Microsoft.EntityFrameworkCore.Design (private assets), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore |
| Api | Microsoft.AspNetCore.OpenApi, Scalar.AspNetCore |
| UnitTests | xunit.v3, Shouldly, NSubstitute, Microsoft.Extensions.TimeProvider.Testing, Microsoft.Extensions.Diagnostics.Testing, coverlet.MTP |
| IntegrationTests | the UnitTests set plus Microsoft.AspNetCore.Mvc.Testing, Testcontainers.PostgreSql, Respawn |
| Local tools | dotnet-ef, dotnet-reportgenerator-globaltool (`dotnet-tools.json`) |

Scrutor is the one convenience package: `Decorate(typeof(ICommandHandler<,>), typeof(ValidationCommandHandlerDecorator<,>))`
replaces about 30 lines of reflection, and assembly scanning registers every handler and repository.

### Handler contracts

```csharp
public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
```

Controllers take the handler they need as an action parameter with `[FromServices]`, so each action shows
exactly which use case it runs.

### Validation decorator

```csharp
internal sealed class ValidationCommandHandlerDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
{
    public async Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        // run every validator, collect failures, throw one ValidationException, else call inner
    }
}
```

Same shape for queries. Query handlers are implemented in Infrastructure, but Scrutor's `Decorate` call runs
after both `AddApplication()` and `AddInfrastructure()` (inside `AddApplication`'s companion
`AddValidationDecorators()`, called last in `Program.cs`), so every handler is wrapped.

### Exception handler mapping

```text
ValidationException          -> 400 ValidationProblemDetails (errors grouped by PropertyName)
DomainValidationException    -> 400 ValidationProblemDetails (errors[ParameterName])
NotFoundException            -> 404
ConflictException            -> 409  + exception.Extensions
BusinessRuleViolationException -> 422 + exception.Extensions
anything else                -> 500, LogError(UnexpectedError), title only
```

Writes through `IProblemDetailsService` so `traceId` and `type` are filled in the same way as framework
errors.

### Paging extension

```csharp
public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
    this IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken)
{
    var totalCount = await query.CountAsync(cancellationToken);
    var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
    return new PagedResult<T>(items, page, pageSize, totalCount);
}
```

`PagedResult<T>` computes `TotalPages`.

### Startup database work

`DatabaseInitializer.InitializeAsync()` runs from `Program.cs` before `app.Run()`:
`if (options.ApplyMigrationsOnStartup) await db.Database.MigrateAsync();`
`if (options.SeedSampleData) await seeder.SeedAsync();` (the seeder returns early when restaurants already
exist). The seeder is filled in by the feature plans; this plan creates it empty.

### Integration test harness

- `Support/ApiFixture` (xUnit v3 assembly fixture): starts `postgres:17-alpine` once per test run with
  Testcontainers, creates the API factory, and resets data with Respawn before each test.
- `Support/QuickBiteApiFactory : WebApplicationFactory<Program>`: environment `Testing`, connection string
  from the container, migrations on, sample data off, `TimeProvider` replaced by a settable `TestClock`, and a
  `SqlCommandCounter` interceptor so tests can assert how many queries an endpoint makes.
- `Support/IntegrationTest : IAsyncLifetime`: base class with an `HttpClient`, response helpers and helpers
  that create restaurants and dishes over HTTP.
- Integration tests run sequentially (`xunit.runner.json`: `parallelizeTestCollections: false`) because
  they share one database.

### Coverage

`dotnet run build/coverage.cs` builds in Release, runs each test project with `--coverlet` (include
`[QuickBite.*]*`, exclude test assemblies, `**/Migrations/*.cs` and code marked `GeneratedCode`,
`CompilerGenerated` or `ExcludeFromCodeCoverage`), merges the Cobertura files with ReportGenerator into
`coverage/report`, and exits with 1 when line or branch coverage is below the threshold (100 by default).

## Tasks

### Repository and build settings

- [x] `dotnet new gitignore`; add `.gitattributes` (`* text=auto eol=lf`, `*.{cmd,bat,ps1} eol=crlf`).
- [x] `dotnet new editorconfig`, trimmed to the rules we use (file-scoped namespaces, `var` when obvious,
      `_camelCase` private fields, `Async` suffix).
- [x] `global.json`: `{ "sdk": { "version": "10.0.100", "rollForward": "latestFeature" } }`.
- [x] `Directory.Build.props`: `TargetFramework net10.0`, `Nullable enable`, `ImplicitUsings enable`,
      `TreatWarningsAsErrors true`, `AnalysisLevel latest-recommended`.
- [x] `Directory.Packages.props` with `ManagePackageVersionsCentrally` and every package above.
- [x] `dotnet new tool-manifest`; `dotnet tool install dotnet-ef`; `dotnet tool install dotnet-reportgenerator-globaltool`.
- [x] Commit: "Add solution skeleton and build settings" (together with the next group).

### Projects

- [x] `dotnet new sln -n QuickBite` (produces `QuickBite.slnx`).
- [x] `dotnet new classlib` for `src/QuickBite.Domain`, `src/QuickBite.Application`, `src/QuickBite.Infrastructure`.
- [x] `dotnet new webapi --use-controllers` for `src/QuickBite.Api`; remove the weather sample.
- [x] `dotnet new classlib` for `tests/QuickBite.UnitTests` and `tests/QuickBite.IntegrationTests`, set
      `OutputType Exe` (xUnit v3), add test packages.
- [x] References: Application → Domain; Infrastructure → Application; Api → Application, Infrastructure;
      UnitTests → Api; IntegrationTests → Api.
- [x] Add all projects to the solution; `dotnet build` is clean.

### Domain building blocks (`src/QuickBite.Domain/Common/`)

- [x] `Entity.cs`: `Guid Id { get; protected init; }`, equality and hash code by id and type.
- [x] `Money.cs`: `sealed record Money` with `Amount`, `static Zero`, `static Of(decimal)` (rounds, rejects
      negative), `+`, `*` by `int`, comparison operators, `ToString("0.00")`.
- [x] `DomainException.cs` (abstract, `virtual IReadOnlyDictionary<string, object?> Extensions`),
      `DomainValidationException.cs` (with `ParameterName`), `ConflictException.cs`,
      `BusinessRuleViolationException.cs`.
- [x] `Guard.cs`: `internal static` helpers `Required(string?, name, maxLength)`, `InRange(int, min, max, name)`,
      used by aggregates.
- [x] Commit: "Add domain building blocks".

### Application building blocks (`src/QuickBite.Application/Common/`)

- [x] `Messaging/ICommandHandler.cs`, `Messaging/IQueryHandler.cs`.
- [x] `Validation/ValidationCommandHandlerDecorator.cs`, `Validation/ValidationQueryHandlerDecorator.cs`.
- [x] `Exceptions/NotFoundException.cs` (`static For<T>(Guid id)` builds "Restaurant '…' was not found."),
      `Exceptions/ConcurrencyConflictException.cs`.
- [x] `Persistence/IUnitOfWork.cs`.
- [x] `Paging/PagedResult.cs`, `Paging/IPagedQuery.cs`, `Paging/PagedQueryValidator.cs`,
      `Paging/PagingDefaults.cs` (`DefaultPageSize = 20`, `MaxPageSize = 100`).
- [x] `Sorting/SortDirection.cs` with `TryParse(string?, out SortDirection)` (empty means `Asc`).
- [x] `DependencyInjection.cs`: `AddApplication()` (validators, command handlers via Scrutor scan),
      `AddValidationDecorators()`.
- [x] Commit: "Add CQRS handler contracts and validation decorators".

### Infrastructure building blocks

- [x] `Persistence/QuickBiteDbContext.cs`: implements `IUnitOfWork`; `ApplyConfigurationsFromAssembly`;
      `ConfigureConventions`: `Money` ↔ `decimal` converter with precision (12,2); `SaveChangesAsync` override
      translating `DbUpdateConcurrencyException` and `PostgresException` (23505 on `ix_customers_email`).
- [x] `Persistence/MoneyConverter.cs`.
- [x] `Persistence/QueryableExtensions.cs` (`ToPagedResultAsync`).
- [x] `Persistence/DatabaseOptions.cs`, `Persistence/DatabaseInitializer.cs`, `Persistence/SampleDataSeeder.cs`.
- [x] `DependencyInjection.cs`: `AddInfrastructure(IConfiguration)`: `AddDbContext` with `UseNpgsql` +
      `UseSnakeCaseNamingConvention`, `IUnitOfWork`, `TimeProvider.System`, repositories and query handlers
      via Scrutor scan, health check `AddDbContextCheck<QuickBiteDbContext>()`.
- [x] Commit: "Add EF Core persistence and paging extension".

### API host

- [x] `Common/GlobalExceptionHandler.cs` and `Common/ApiLog.cs` (`[LoggerMessage]` UnexpectedError).
- [x] `Program.cs`: controllers with `JsonStringEnumConverter(allowIntegerValues: false)`, `AddProblemDetails`,
      `AddExceptionHandler<GlobalExceptionHandler>`, `AddApplication`, `AddInfrastructure`,
      `AddValidationDecorators`, OpenAPI + Scalar when `OpenApi:Enabled`, `MapHealthChecks("/health")`,
      `DatabaseInitializer`, `public partial class Program;` for tests.
- [x] `appsettings.json` (flags off, delivery fee defaults), `appsettings.Development.json` (local
      connection string, flags on).
- [x] `Properties/launchSettings.json`: http profile on port 5080, launch URL `scalar`.
- [x] Commit: "Add global exception handler and API host setup".

### Docker

- [x] `docker-compose.yml`: `db` (`postgres:17-alpine`, user/password/db `quickbite`, port `5432`, volume
      `quickbite-data`, `pg_isready` health check); `api` (build `Dockerfile`, port `8080`,
      `ConnectionStrings__QuickBite` pointing at `db`, flags on, `depends_on: db: condition: service_healthy`).
- [x] `Dockerfile`: multi-stage, `mcr.microsoft.com/dotnet/sdk:10.0` build, `mcr.microsoft.com/dotnet/aspnet:10.0` runtime,
      non-root user.
- [x] `.dockerignore` (`bin/`, `obj/`, `tests/`, `.git/`).
- [x] Commit: "Add docker compose and Dockerfile".

### Tests and coverage

- [x] UnitTests: `Common/MoneyTests.cs`, `Common/EntityTests.cs`, `Common/ValidationDecoratorTests.cs`,
      `Common/PagedQueryValidatorTests.cs`, `Common/PagedResultTests.cs`, `Common/SortDirectionTests.cs`,
      `Common/NotFoundExceptionTests.cs`, `Api/GlobalExceptionHandlerTests.cs`.
- [x] IntegrationTests: `Infrastructure/PostgresFixture.cs`, `QuickBiteApiFactory.cs`, `IntegrationTestBase.cs`,
      `SqlCommandCounter.cs`, `xunit.runner.json`.
- [x] IntegrationTests: `Common/PagingTests.cs`, `Common/MalformedRequestTests.cs`, `Common/HealthTests.cs`,
      `Common/OpenApiTests.cs`, `Common/DatabaseInitializerTests.cs`.
- [x] `build/coverage.cs` (replaces `coverlet.runsettings` and the two shell scripts; see Checklist).
- [x] Commit: "Add test projects, harness and coverage gate".

### CI and docs

- [x] `.github/workflows/ci.yml`: on push and pull request to `main`; `ubuntu-latest`; checkout;
      `actions/setup-dotnet` with `global-json-file`; `dotnet tool restore`; `dotnet build -c Release`;
      `dotnet run build/coverage.cs`; upload `coverage/report` as an artifact.
- [x] `README.md` first version: prerequisites, run with Docker, run tests, coverage, project layout,
      error convention (400 vs 422). Design notes grow with each feature.
- [x] Commit: "Add CI workflow and README".
- [x] Update spec 000 changelog row to `shipped` once all boxes here are ticked and CI is green.
      The first push to GitHub ran CI green on 2026-12-19: 364 unit and 167 integration tests, coverage gate
      at 100%.

## Test Plan

Commands:

```bash
dotnet build -c Release
dotnet test tests/QuickBite.UnitTests
dotnet test tests/QuickBite.IntegrationTests      # needs Docker running
./build/coverage.sh                               # or build\coverage.ps1 on Windows; fails below 100%
```

Requirement → test mapping:

| FR | Test(s) |
| --- | --- |
| 1 | `GlobalExceptionHandlerTests.TryHandleAsync_ValidationException_Returns400WithFieldErrors`, `MalformedRequestTests.InvalidJson_Returns400` |
| 2 | `GlobalExceptionHandlerTests` one test per mapping (404, 409, 422, 500), `DomainValidationException_Returns400` |
| 3 | `GlobalExceptionHandlerTests.TryHandleAsync_UnexpectedException_Returns500WithoutMessage` |
| 4 | `PagingTests.ToPagedResultAsync_ReturnsRequestedPageAndTotals`, `PagedResultTests` |
| 5 | `PagedQueryValidatorTests` (page 0, page size 0 and 101 rejected; defaults valid) |
| 6 | `PagingTests.ToPagedResultAsync_PagePastEnd_ReturnsEmptyItemsWithTotals` |
| 7 | `MoneyTests` (rounding, negative rejected, arithmetic, formatting) |
| 8 | feature integration tests assert UTC offsets on `joinedAt` / `placedAt` |
| 9 | `MalformedRequestTests.NumericEnumValue_Returns400`; feature tests assert enum names in bodies |
| 10, 11 | `DatabaseInitializerTests.Initialize_EmptyDatabase_MigratesAndSeedsOnce` |
| 12 | `GlobalExceptionHandlerTests.TryHandleAsync_UnexpectedException_LogsError` (`FakeLogger`) |
| 13 | `HealthTests.Health_DatabaseUp_ReturnsHealthy` |
| 14 | `OpenApiTests.OpenApiDocument_WhenEnabled_IsServed` |

Coverage gate: 100% line and branch on hand-written code across both test projects, migrations excluded.
Browser-level checks are not needed (no UI); the Scalar page is checked manually once.
