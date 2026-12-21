# Plan 02: Vegetarian dishes

## Reference to Spec

**Spec:** [`docs/specs/002-menu/spec.md`](../../specs/002-menu/spec.md), v2
**Created:** 2026-12-19

## Checklist

- [x] Sprint 1 complete and tagged `sprint-1`; its last migration is `20261219083014_AddOrders`.
- [x] Resolved 2026-12-19: an edit that leaves out `isVegetarian` keeps the dish's current flag (spec DR-008).
- [x] Resolved 2026-12-19: an add that leaves out `isVegetarian` creates a dish that is not vegetarian.
- [x] Resolved 2026-12-19: a proposal to make every dish vegetarian by default was weighed against US-15 AC2
      ("every dish that existed before this change is treated as not vegetarian") and dropped; the brief is
      followed for both existing and new dishes.
- [x] Changed during implementation (2026-12-19):
  - One commit instead of two: the new `Dish.Create` parameter forces the seeder and the integration tests
    that build a `DishDto` to change in the same step.
  - The handler tests are two theories, `Add_VegetarianFlag_DefaultsToFalse` and
    `Update_VegetarianFlag_IsKeptWhenLeftOut`, each covering a missing value, `true` and `false`.
  - EF Core did scaffold `defaultValue: false` by itself; the generated SQL is the single `ALTER TABLE`.
  - A `vegetarianOnly` value that is not a boolean is reported by model binding under the key
    `VegetarianOnly`, not `vegetarianOnly`. Every query value that fails to bind already behaves this way
    (`availableOnly=maybe`, `page=abc`), so it is left as it is; the test asserts the real key.
  - The `.http` dosa (US-05) now sends `isVegetarian: true`, so the US-06 edit, which leaves the flag out,
    also shows it being kept.
  - The upgrade was also checked on the Docker volume from Sprint 1: before and after starting the new image,
    the dish and order checksums matched, the new migration was recorded, and all 38 existing dishes read as
    not vegetarian.
- Layers touched: `Domain/Dishes`, `Application/Dishes`, `Infrastructure/Dishes`, `Infrastructure/Persistence`
  (migration, sample data), `Api/Dishes`, the `.http` file, README.
- After this plan: plan 004-02 (cancellation reason), which adds its case to the upgrade test created here.

## Technical Design

### Files changed

```text
src/QuickBite.Domain/Dishes/Dish.cs                         IsVegetarian; Create(..., isVegetarian); UpdateDetails(..., isVegetarian)
src/QuickBite.Application/Dishes/DishDto.cs                 IsVegetarian in the record, Projection and From
src/QuickBite.Application/Dishes/AddDish/AddDishCommand.cs  bool? IsVegetarian; handler passes IsVegetarian ?? false
src/QuickBite.Application/Dishes/UpdateDish/UpdateDishCommand.cs   bool? IsVegetarian; handler passes IsVegetarian ?? dish.IsVegetarian
src/QuickBite.Application/Dishes/BrowseMenu/BrowseMenuQuery.cs     bool? VegetarianOnly, after AvailableOnly
src/QuickBite.Infrastructure/Dishes/DishConfiguration.cs    IsVegetarian required
src/QuickBite.Infrastructure/Dishes/BrowseMenuQueryHandler.cs      VegetarianOnly filter
src/QuickBite.Infrastructure/Persistence/SampleDataSeeder.cs       Veg / NonVeg column in the sample table
src/QuickBite.Infrastructure/Persistence/Migrations/<timestamp>_AddDishVegetarianFlag.cs
src/QuickBite.Api/Dishes/DishRequests.cs                    DishRequest.IsVegetarian, BrowseMenuRequest.VegetarianOnly
src/QuickBite.Api/Dishes/DishesController.cs                passes both through
tests/QuickBite.IntegrationTests/Common/MigrationUpgradeTests.cs  new
```

### Domain

```csharp
public bool IsVegetarian { get; private set; }

public static Dish Create(Guid restaurantId, string? name, string? description, decimal price,
                          DishCategory category, bool isVegetarian) { ... IsVegetarian = isVegetarian ... }

public void UpdateDetails(string? name, string? description, decimal price, DishCategory category, bool isVegetarian)
```

Both parameters are required in the domain. "Missing means false on add, unchanged on edit" is a rule about
clients written for Sprint 1, so it lives in the two handlers, not in `Dish`. A required parameter also
stops any caller from resetting the flag by accident.

### Handlers

```csharp
// AddDishCommandHandler
Dish.Create(command.RestaurantId, command.Name, command.Description, command.Price.GetValueOrDefault(),
            EnumNames.Parse<DishCategory>(command.Category), command.IsVegetarian ?? false);

// UpdateDishCommandHandler
dish.UpdateDetails(command.Name, command.Description, command.Price.GetValueOrDefault(),
                   EnumNames.Parse<DishCategory>(command.Category), command.IsVegetarian ?? dish.IsVegetarian);
```

### Persistence

- `DishConfiguration`: `builder.Property(d => d.IsVegetarian).IsRequired();`. No default value in the model.
- Migration `AddDishVegetarianFlag`: one `AddColumn<bool>("is_vegetarian", "dishes", nullable: false,
  defaultValue: false)`. EF Core is expected to scaffold the default for a new non-nullable column; the
  review confirms it (or adds it by hand) and checks that the generated SQL is a single
  `ALTER TABLE dishes ADD is_vegetarian boolean NOT NULL DEFAULT FALSE` with no other statement.
- Sample data: the dish table gains a `Veg` / `NonVeg` column. 26 of the 34 dishes are vegetarian; the meat
  and fish dishes (Butter Chicken, Rogan Josh, Prawn Rava Fry, Fish Thali, Chicken Sukka, Crab Masala,
  Chicken Tikka, Seekh Kebab) are not.

### Upgrade test

`MigrationUpgradeTests` creates its own database in the shared PostgreSQL container, so the other tests'
database is untouched:

1. `CREATE DATABASE` with a unique name; build a `QuickBiteDbContext` for it through `AddInfrastructure`.
2. `IMigrator.MigrateAsync("20261219083014_AddOrders")`: the schema Sprint 1 shipped with.
3. Insert a restaurant and two dishes with plain SQL, using the Sprint 1 columns only.
4. `MigrateAsync()` to the latest migration.
5. Read the dishes through EF Core: names, descriptions, prices, categories and availability unchanged,
   `IsVegetarian` false for both.
6. Drop the database.

The class keeps the Sprint 1 inserts in one helper so plan 004-02 can add an order to the same data.

## Tasks

- [x] Domain: `Dish.IsVegetarian`, `Create` and `UpdateDetails` parameters; update every caller.
- [x] Unit tests: `DishTests` for the flag on create, on edit and on a rejected edit.
- [x] Application: `DishDto`, `AddDishCommand`, `UpdateDishCommand`, `BrowseMenuQuery`.
- [x] Unit tests: handler tests for add without the flag, edit without the flag, edit with `false`.
- [x] Commit: "Add a vegetarian flag to dishes".
- [x] Infrastructure: `DishConfiguration`, `BrowseMenuQueryHandler` filter, sample data flags.
- [x] Migration `AddDishVegetarianFlag`; review the C# and the generated SQL.
- [x] Api: request records and controller.
- [x] Integration tests: `AddDishTests`, `UpdateDishTests`, `BrowseMenuTests`, `DatabaseInitializerTests`
      (26 vegetarian dishes), new `MigrationUpgradeTests`.
- [x] Commit: "Store the vegetarian flag and filter the menu by it".
- [x] `.http`: US-15 requests: add a vegetarian dish, edit it without the flag, clear it, browse vegetarian
      only, an invalid `vegetarianOnly` value (400).
- [x] README: sample data note, the upgrade rule and how the upgrade test proves it.
- [x] Coverage gate at 100%; Docker stack upgraded in place from the Sprint 1 volume (not recreated) and the
      `.http` file replayed.
- [x] Commit; update the spec 002 changelog row to `shipped`.

## Test Plan

| FR | Test(s) |
| --- | --- |
| 17 | `DishTests.Create_StoresTheVegetarianFlag` (theory), `UpdateDetails_ReplacesTheVegetarianFlag`, `UpdateDetails_InvalidValue_ThrowsAndLeavesDishUnchanged` (flag unchanged); `AddDishTests.Add_VegetarianDish_ReturnsTheFlag`, `Add_NonBooleanVegetarianFlag_Returns400` |
| 18 | `DishHandlerTests.Add_VegetarianFlag_DefaultsToFalse`, `Update_VegetarianFlag_IsKeptWhenLeftOut` (theories); `AddDishTests.Add_WithoutVegetarianFlag_IsNotVegetarian`; `UpdateDishTests.Update_WithoutVegetarianFlag_KeepsIt`, `Update_WithFalse_ClearsIt` |
| 19 | `MigrationUpgradeTests.Upgrade_KeepsSprint1Dishes_AsNotVegetarian` |
| 20 | `BrowseMenuTests.Browse_EveryDishShowsWhetherItIsVegetarian`; `AddDishTests.Add_ValidBody_Returns201WithLocationAndAvailableDish` and `UpdateDishTests.Update_ValidBody_ReplacesAllValues` (full DTO) |
| 21 | `BrowseMenuTests.Browse_VegetarianOnly_ReturnsOnlyVegetarianDishes`, `Browse_VegetarianOnlyWithOtherFilters` (theory), `Browse_VegetarianAndAvailableOnly_LeavesOutVegetarianDishesOffSale`, `Browse_InvalidParameters_Returns400` (`vegetarianOnly=maybe`) |

Unchanged v1 behaviour is covered by the existing tests, updated only for the new parameters.
`DatabaseInitializerTests` also checks the 26 vegetarian sample dishes. Coverage gate stays at 100%.
