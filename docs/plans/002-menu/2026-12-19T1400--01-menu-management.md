# Plan 01: Menu management

## Reference to Spec

**Spec:** [`docs/specs/002-menu/spec.md`](../../specs/002-menu/spec.md), v1
**Created:** 2026-12-19

## Checklist

- [x] Plan 000-platform/01 complete; plan 001-restaurants/01 complete except the details query.
- [x] Resolved 2026-12-19: prices with more than two decimals are rounded half away from zero, not rejected
      (spec DR-006).
- [x] Confirmed in review 2026-12-19: `maxPrice` is inclusive (a ₹250 dish shows for `maxPrice=250`).
- [x] Changed during implementation (2026-12-19):
  - One file per use case, as in plan 001: `DishDto.Projection` replaces `DishMappings.cs`, `MenuSortFields`
    sits in `BrowseMenuQuery.cs`, and the shared "load through the restaurant" lookup is one extension
    method, `DishLookup.GetForRestaurantAsync`.
  - `category` arrives as text in requests and commands and is checked by the validator (`DishCategories`
    parses names in any case and rejects numbers). With an enum-typed field, "Soup" would fail JSON parsing
    with a framework message instead of the spec's message.
  - `price` is `decimal?` in requests, so a missing price gets "Price is required." instead of being read as
    0. Missing category gets "Category is required." (spec 002 validation table updated).
  - The price rule is `Dish.IsValidPrice`, called by both the validator and the domain guard, and its
    message is `Dish.PriceRuleMessage`, so the two cannot disagree.
  - `UpdateDetails` checks every value before assigning any, so a rejected edit leaves the dish unchanged.
  - `Money` is an EF Core complex type (see plan 000), so the browse query compares `d.Price.Amount` directly.
- Unblocks: plan 001's restaurant details query (available dish count) and plan 004 (order placement needs
  `IDishRepository.GetByIdsAsync`).
- Layers touched: `Domain/Dishes`, `Application/Dishes`, `Infrastructure/Dishes`, `Api/Dishes`,
  `Persistence/Migrations`, `SampleDataSeeder`.

## Technical Design

### Files

```text
src/QuickBite.Domain/Dishes/
  Dish.cs  DishCategory.cs  IDishRepository.cs
src/QuickBite.Application/Dishes/
  DishDto.cs  DishRules.cs (field rules, DishCategories)  DishLookup.cs
  AddDish/              AddDishCommand.cs               (command, validator, handler)
  UpdateDish/           UpdateDishCommand.cs            (command, validator, handler)
  SetDishAvailability/  SetDishAvailabilityCommand.cs   (command, validator, handler)
  GetDish/              GetDishQuery.cs
  BrowseMenu/           BrowseMenuQuery.cs              (query, MenuSortFields, validator)
src/QuickBite.Infrastructure/Dishes/
  DishConfiguration.cs  DishRepository.cs  GetDishQueryHandler.cs  BrowseMenuQueryHandler.cs
src/QuickBite.Api/Dishes/
  DishesController.cs  DishRequests.cs
```

### Shared rules

Add and edit validate the same four fields. `DishRules` holds FluentValidation extension methods
(`ValidDishName()`, `ValidDescription()`, `ValidPrice()`, `ValidCategory()`) built from the constants on
`Dish`, so both validators read as one line per field and cannot drift.

Price rule: `ValidPrice()` checks `Math.Round(price, 2, MidpointRounding.AwayFromZero)` is greater than 0
and at most 10000. `Dish` stores `Money.Of(price)`, which applies the same rounding, and its guard checks
the rounded amount, so validator and domain agree on edge values like `0.004` and `10000.004`.

### Domain sketch

```csharp
public sealed class Dish : Entity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const decimal MaxPrice = 10_000m;

    public Guid RestaurantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public Money Price { get; private set; } = null!;
    public DishCategory Category { get; private set; }
    public bool IsAvailable { get; private set; }

    public static Dish Create(Guid restaurantId, string name, string? description, decimal price, DishCategory category) { ... IsAvailable = true }
    public void UpdateDetails(string name, string? description, decimal price, DishCategory category) { ... }
    public void MarkAvailable() => IsAvailable = true;
    public void MarkUnavailable() => IsAvailable = false;
    public bool BelongsTo(Guid restaurantId) => RestaurantId == restaurantId;
}
```

Handlers for update and availability share a private lookup: load the dish, throw
`NotFoundException` when it is null or `!dish.BelongsTo(restaurantId)`.

### Persistence

`DishConfiguration`: table `dishes`; `Price` precision (10,2); `Category` `HasConversion<string>()` max length
20; FK to `restaurants` with `DeleteBehavior.Restrict`; index `(RestaurantId, Name)`;
`ToTable(t => t.HasCheckConstraint("ck_dishes_price_range", "price > 0 AND price <= 10000"))`.
`DishRepository.GetByIdsAsync` uses `Where(d => ids.Contains(d.Id))` (one query, `= ANY(@ids)` in SQL).

### Browse query

Filters: `RestaurantId` always; `Category` if given; `Price.Amount <= MaxPrice` if given (a complex type
property, compared as `price <= @maxPrice`); `IsAvailable` if `AvailableOnly == true`. Sort by `price` or
`name` with the same switch pattern as restaurants, then `ThenBy(d => d.Id)`. The handler first checks the
restaurant exists (`AnyAsync`) and throws `NotFoundException` otherwise, so an unknown restaurant is `404`
and a real restaurant with no matching dishes is an empty page.

## Tasks

- [x] Domain: `DishCategory`, `Dish`, `IDishRepository` (`GetByIdAsync`, `GetByIdsAsync`, `Add`).
- [x] Unit tests: `DishTests`.
- [x] Commit: "Add Dish aggregate".
- [x] Application: `DishDto`, `DishMappings`, `MenuSortFields`, `DishRules`.
- [x] Application: add, update, set availability (command, validator, handler each); `GetDishQuery`;
      `BrowseMenuQuery` + validator.
- [x] Unit tests: the four validators (price boundaries 0, 0.004, 0.005, 0.01, 10000, 10000.004, 10000.005,
      10000.01) and three handlers.
- [x] Commit: "Add menu commands and queries".
- [x] Infrastructure: `DishConfiguration`, `DishRepository`, `DbSet<Dish> Dishes`, `GetDishQueryHandler`,
      `BrowseMenuQueryHandler`.
- [x] Migration: `dotnet ef migrations add AddDishes ...`; check the generated SQL has the FK restrict,
      index and check constraint.
- [x] Api: `DishesController` with `[Route("api/restaurants/{restaurantId:guid}/dishes")]` and request records.
- [x] Seed: 4 to 6 dishes per sample restaurant across all categories, one unavailable dish each. Saffron
      Table gets Paneer Tikka ₹160.00 (Starter), Veg Biryani ₹249.99 (MainCourse), Butter Chicken ₹250.00
      (MainCourse), Gulab Jamun ₹90.00 (Dessert), Masala Chai ₹40.00 (Beverage) and Rogan Josh ₹380.00
      (MainCourse, unavailable), so the brief's three fee examples are one order each: 2 × Paneer Tikka =
      ₹320.00, Veg Biryani + Butter Chicken = ₹499.99, 2 × Butter Chicken = ₹500.00. Listed in the README.
- [x] Integration tests: `AddDishTests`, `UpdateDishTests`, `SetDishAvailabilityTests`, `BrowseMenuTests`.
- [x] `.http`: US-05 to US-08 including failure cases.
- [x] Commit: "Add menu endpoints, migration and sample dishes".
- [x] Return to plan 001's restaurant details task.
- [x] Update spec 002 changelog row to `shipped`.

## Test Plan

| FR | Test(s) |
| --- | --- |
| 1 | `DishTests.Create_SetsAllFields`, `Create_InvalidName_Throws`, `Create_DescriptionTooLong_Throws`, `AddDishCommandValidatorTests`, `AddDishTests.Add_InvalidBody_Returns400` (theory) |
| 2 | `DishTests.Create_PriceOutOfRange_Throws` (theory 0, -1, 0.004, 10000.005), `DishTests.Create_RoundsPriceToTwoDecimals` (99.999 → 100.00, 10000.004 → 10000.00), validator boundary theories, `AddDishTests.Add_PriceOutOfRange_Returns400`, `AddDishTests.Add_ThreeDecimalPrice_IsRounded` |
| 3 | `DishTests.Create_IsAvailableByDefault`, `AddDishTests.Add_NewDish_IsAvailable` |
| 4 | `AddDishCommandHandlerTests.Handle_UnknownRestaurant_ThrowsNotFound`, `AddDishTests.Add_UnknownRestaurant_Returns404` |
| 5 | `AddDishTests.Add_ValidBody_Returns201WithLocation` |
| 6 | `DishTests.UpdateDetails_ReplacesValues`, `UpdateDetails_InvalidValues_Throw`, `UpdateDishCommandValidatorTests`, `UpdateDishTests` |
| 7 | `GetOrderDetailsTests.GetById_AfterDishEdited_KeepsOriginalNameAndPrice` (plan 004) |
| 8 | `DishTests.Availability_TogglesAndIsIdempotent`, `SetDishAvailabilityTests.SetAvailability_BothWays` |
| 9 | design: no delete method on `Dish`, no delete endpoint; FK restrict checked in `AddDishes` migration review |
| 10 | `OrderPlaceTests.Place_UnavailableDish_Throws` and `PlaceOrderTests.Place_UnavailableDish_Returns422` (plan 004) |
| 11 | handler tests for missing dish and dish under another restaurant; `UpdateDishTests.Update_DishOfOtherRestaurant_Returns404`, `GetDish` 404 test |
| 12 | `BrowseMenuTests.Browse_ByCategory`, `Browse_ByMaxPrice_IsInclusive`, `Browse_AvailableOnly`, `Browse_AllFiltersCombined` |
| 13 | `BrowseMenuTests.Browse_SortedBy_ReturnsExpectedOrder` (theory), `Browse_NoSort_DefaultsToNameAscending` |
| 14 | `BrowseMenuQueryValidatorTests`, `BrowseMenuTests.Browse_InvalidSort_Returns400` |
| 15 | `BrowseMenuTests.Browse_SecondPage_ReturnsTotals` |
| 16 | `BrowseMenuTests.Browse_UnknownRestaurant_Returns404` |

Coverage gate stays at 100%.
