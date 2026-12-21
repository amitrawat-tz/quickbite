# Plan 01: Restaurant onboarding and browsing

## Reference to Spec

**Spec:** [`docs/specs/001-restaurants/spec.md`](../../specs/001-restaurants/spec.md), v1
**Created:** 2026-12-19

## Checklist

- [x] Plan [000-platform/01](../000-platform/2026-12-19T1300--01-solution-foundation.md) complete.
- [x] Confirmed in review 2026-12-19: city has no length limit in the brief; this plan uses 100 characters.
- [x] Confirmed in review 2026-12-19: no story covers editing restaurant details; v1 leaves it out.
- [x] Changed during implementation (2026-12-19):
  - Each use case is one file holding its command or query record, validator and handler, so a story reads
    top to bottom in one place. Projections live on the DTO (`RestaurantDto.Projection`) instead of a
    separate `RestaurantMappings.cs`, and `RestaurantSortFields` sits in `BrowseRestaurantsQuery.cs`. Request
    records share `RestaurantRequests.cs`.
  - The city filter uses PostgreSQL `ILIKE` with the input escaped (`LikePattern`), a case-insensitive
    equality that EF Core can translate. `lower(city) = @p` was flagged by the culture analyzers.
  - `IRestaurantRepository.ExistsAsync` added for plan 002 (adding a dish checks the restaurant exists).
- Ordering: the details query (FR-8) counts available dishes, so task "Restaurant details query" runs
  after plan 002's `Dish` persistence task. Everything else runs first.
- Layers touched: `Domain/Restaurants`, `Application/Restaurants`, `Infrastructure/Restaurants`,
  `Api/Restaurants`, `Persistence/Migrations`, `SampleDataSeeder`.

## Technical Design

### Files

```text
src/QuickBite.Domain/Restaurants/
  Restaurant.cs  RestaurantClosedException.cs  IRestaurantRepository.cs
src/QuickBite.Application/Restaurants/
  RestaurantDto.cs              (RestaurantDto with Projection, RestaurantDetailsDto)
  CreateRestaurant/      CreateRestaurantCommand.cs      (command, validator, handler)
  SetRestaurantStatus/   SetRestaurantStatusCommand.cs   (command, validator, handler)
  BrowseRestaurants/     BrowseRestaurantsQuery.cs       (query, RestaurantSortFields, validator)
  GetRestaurantDetails/  GetRestaurantDetailsQuery.cs
src/QuickBite.Infrastructure/Restaurants/
  RestaurantConfiguration.cs  RestaurantRepository.cs
  BrowseRestaurantsQueryHandler.cs  GetRestaurantDetailsQueryHandler.cs
src/QuickBite.Api/Restaurants/
  RestaurantsController.cs  RestaurantRequests.cs
```

### Key code shapes

```csharp
public sealed class Restaurant : Entity
{
    public const int NameMaxLength = 100;
    public const int CityMaxLength = 100;

    private Restaurant() { }   // EF Core

    public string Name { get; private set; } = null!;
    public string City { get; private set; } = null!;
    public bool IsOpen { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    public static Restaurant Create(string name, string city, DateTimeOffset joinedAt) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = Guard.Required(name, nameof(name), NameMaxLength),
        City = Guard.Required(city, nameof(city), CityMaxLength),
        IsOpen = false,
        JoinedAt = joinedAt,
    };

    public void Open() => IsOpen = true;
    public void Close() => IsOpen = false;

    public void EnsureAcceptingOrders()
    {
        if (!IsOpen) throw new RestaurantClosedException(Id, Name);
    }
}
```

Browse handler sorting:

```csharp
var ordered = (sortBy, direction) switch
{
    (RestaurantSortFields.JoinedAt, SortDirection.Desc) => query.OrderByDescending(r => r.JoinedAt),
    (RestaurantSortFields.JoinedAt, _)                  => query.OrderBy(r => r.JoinedAt),
    (_, SortDirection.Desc)                             => query.OrderByDescending(r => r.Name),
    _                                                   => query.OrderBy(r => r.Name),
};
return ordered.ThenBy(r => r.Id).Select(RestaurantDto.Projection).ToPagedResultAsync(...);
```

City filter: `EF.Functions.ILike(r.City, LikePattern.Escape(city.Trim()), "\\")`, a case-insensitive equality
(`%` and `_` in the input match themselves).

Details: one query projecting `AvailableDishCount = db.Dishes.Count(d => d.RestaurantId == r.Id && d.IsAvailable)`.

Controller: `[ApiController] [Route("api/restaurants")]`; `Create` returns
`CreatedAtAction(nameof(GetById), new { restaurantId = dto.Id }, dto)`.

`isOpen` in `SetRestaurantStatusRequest` is `bool?` with `[Required]`-equivalent validation in the command
validator (`NotNull`), so a missing field gives `400` rather than silently meaning `false`.

## Tasks

- [x] Domain: `Restaurant`, `RestaurantClosedException` (422, message names the restaurant),
      `IRestaurantRepository` (`GetByIdAsync`, `Add`).
- [x] Unit tests: `RestaurantTests`.
- [x] Commit: "Add Restaurant aggregate".
- [x] Application: DTOs, mappings (`Expression<Func<Restaurant, RestaurantDto>> ToDto` shared by handlers
      and queries), `RestaurantSortFields` (`Name = "name"`, `JoinedAt = "joinedAt"`, `All`).
- [x] Application: create command + validator + handler; set status command + validator + handler.
- [x] Application: browse query + validator (inherits `PagedQueryValidator`); details query record.
- [x] Unit tests: validators and both command handlers.
- [x] Commit: "Add restaurant commands and queries".
- [x] Infrastructure: `RestaurantConfiguration` (table `restaurants`, lengths, required), `RestaurantRepository`,
      `DbSet<Restaurant> Restaurants`.
- [x] Infrastructure: `BrowseRestaurantsQueryHandler`.
- [x] Migration: `dotnet ef migrations add AddRestaurants -p src/QuickBite.Infrastructure -s src/QuickBite.Api -o Persistence/Migrations`.
- [x] Api: `RestaurantsController` (create, browse, get by id, set status) and request records.
- [x] Seed: 6 restaurants (Saffron Table, Idli & Co in Bengaluru; Konkan Kitchen, Vada Pav Street in
      Mumbai; Tandoor Trail, Chaat Corner in Delhi), Vada Pav Street and Chaat Corner closed.
- [x] Integration tests: `CreateRestaurantTests`, `BrowseRestaurantsTests`, `SetRestaurantStatusTests`.
- [x] `.http`: US-01 to US-04 requests including failure cases.
- [x] Commit: "Add restaurant endpoints, migration and sample restaurants".
- [x] Restaurant details query (after plan 002 `Dish` persistence): `GetRestaurantDetailsQueryHandler`,
      `GetRestaurantDetailsTests`, `.http` US-03 requests. Commit: "Add restaurant details with available dish count".
- [x] Update spec 001 changelog row to `shipped`.

## Test Plan

Commands: `dotnet test tests/QuickBite.UnitTests --filter "FullyQualifiedName~Restaurants"`,
`dotnet test tests/QuickBite.IntegrationTests --filter "FullyQualifiedName~Restaurants"`, then the full
coverage script.

| FR | Test(s) |
| --- | --- |
| 1 | `RestaurantTests.Create_TrimsNameAndCity`, `Create_InvalidName_Throws` (theory), `CreateRestaurantCommandValidatorTests`, `CreateRestaurantTests.Create_InvalidBody_Returns400` (theory) |
| 2 | `RestaurantTests.Create_StartsClosedAndRecordsJoinTime`, `CreateRestaurantTests.Create_NewRestaurant_IsClosed` |
| 3 | `CreateRestaurantTests.Create_ValidBody_Returns201WithLocation` |
| 4 | `BrowseRestaurantsTests.Browse_ByCity_IgnoresCase`, `Browse_ByOpenStatus`, `Browse_ByCityAndOpenStatus` |
| 5 | `BrowseRestaurantsTests.Browse_SortedBy_ReturnsExpectedOrder` (theory over name/joinedAt × asc/desc), `Browse_NoSort_DefaultsToNameAscending` |
| 6 | `BrowseRestaurantsQueryValidatorTests`, `BrowseRestaurantsTests.Browse_InvalidSort_Returns400` |
| 7 | `BrowseRestaurantsTests.Browse_SecondPage_ReturnsTotals` |
| 8 | `GetRestaurantDetailsTests.GetById_CountsOnlyAvailableDishes` |
| 9 | `GetRestaurantDetailsTests.GetById_Unknown_Returns404` |
| 10 | `RestaurantTests.OpenAndClose_AreIdempotent`, `SetRestaurantStatusCommandHandlerTests`, `SetRestaurantStatusTests.SetStatus_OpenThenClose` |
| 11 | `BrowseRestaurantsTests.Browse_IncludesClosedRestaurants` |
| 12 | `AdvanceOrderStatusTests.Advance_AfterRestaurantCloses_StillWorks` (plan 004) |
| 13 | `SetRestaurantStatusCommandHandlerTests.Handle_UnknownRestaurant_ThrowsNotFound`, `SetRestaurantStatusTests.SetStatus_Unknown_Returns404` |

`EnsureAcceptingOrders` is unit-tested here (`RestaurantTests.EnsureAcceptingOrders_WhenClosed_Throws`) and
used in plan 004. Coverage gate stays at 100%.
