# 002 Menu

## Overview

Every restaurant publishes its own menu of dishes. A restaurant manager adds dishes, edits them and takes
them off sale when they run out; customers browse a restaurant's menu with filters, sorting and paging.
A dish is never deleted, so orders that include it stay intact. Covers user stories US-05 to US-08
(Sprint 1, Part A) and, from v2, US-15: dishes can be marked vegetarian and the menu filtered to them
(Sprint 2). In code the feature folder is `Dishes/`, after the `Dish` aggregate.

## Changelog

| Version | Date       | Status  | Summary                                                       | Plan                                                                                                   |
| ------- | ---------- | ------- | ------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------ |
| v2      | 2026-12-19 | shipped | Vegetarian flag on dishes and a vegetarian-only menu filter (US-15) | [2026-12-19T1600--02-vegetarian-dishes](../../plans/002-menu/2026-12-19T1600--02-vegetarian-dishes.md) |
| v1      | 2026-12-19 | shipped | Add, edit, take off sale and browse dishes (US-05–08)         | [2026-12-19T1400--01-menu-management](../../plans/002-menu/2026-12-19T1400--01-menu-management.md)      |

## Business Scope

- **Problem.** Customers can only order what a restaurant offers, at the price it currently charges.
  Managers need to keep the menu accurate and stop customers ordering dishes that have run out.
- **Stakeholders.** Restaurant manager (maintains the menu), customer (browses it, and from v2 looks for
  food that suits their diet).
- **Success looks like.** A manager can add a dish and it is orderable at once; editing a price affects
  only future orders; a dish taken off sale cannot be ordered but still shows in past orders; customers
  can find dishes by category and budget, and (v2) can see and filter vegetarian dishes. Dishes that
  existed before v2 keep all their data and count as not vegetarian.

## Out of Scope

- Deleting dishes (forbidden by US-07 AC2).
- Other dietary labels (vegan, gluten-free, spice level); v2 adds only the vegetarian flag.
- Images, tags, allergens, stock counts, dish search by text.
- Moving a dish to another restaurant.

## Functional Requirements

1. The restaurant manager can add a dish with a name (required, at most 100 characters), an optional
   description (at most 500 characters), a price and a category (`Starter`, `MainCourse`, `Dessert` or
   `Beverage`). (US-05 AC1)
2. The system shall round a price to two decimal places (half away from zero) and reject it with `400`
   when the rounded value is not greater than ₹0 or is above ₹10,000. (US-05 AC2, money rule)
3. The system shall make every new dish available for ordering. (US-05 AC3)
4. The system shall return `404` when adding a dish to a restaurant that does not exist. (US-05 AC4)
5. The system shall respond to a successful add with `201 Created`, the dish and a `Location` header
   pointing to it.
6. The restaurant manager can replace a dish's name, description, price and category, under the same
   rules as adding one. (US-06 AC1)
7. The system shall leave every placed order unchanged when a dish's name or price changes. (US-06 AC2)
8. The restaurant manager can switch a dish between available and unavailable. (US-07 AC1)
9. The system shall never delete a dish. (US-07 AC2)
10. The system shall refuse to add an unavailable dish to a new order (enforced by order placement,
    spec 004). (US-07 AC3)
11. The system shall return `404` when editing, viewing or changing availability of a dish that does not
    exist or belongs to a different restaurant than the one in the route.
12. Customers can browse a restaurant's menu filtered by category, by maximum price (inclusive) and to
    available dishes only. (US-08 AC1)
13. Customers can sort the menu by price or by name, ascending or descending; the default is name ascending.
    (US-08 AC2)
14. The system shall reject a sort field other than `price` or `name`, or a sort direction other than `asc`
    or `desc`, with `400`. (US-08 AC2)
15. The system shall return the menu one page at a time with total counts. (US-08 AC3)
16. The system shall return `404` when browsing the menu of a restaurant that does not exist. (US-08 AC4)
17. The restaurant manager can mark a dish as vegetarian or not when adding or editing it. (US-15 AC1, v2)
18. The system shall treat a dish added without the vegetarian flag as not vegetarian, and keep a dish's
    current flag when an edit leaves it out. (v2, DR-008)
19. The system shall treat every dish that existed before v2 as not vegetarian, without changing or losing
    any other dish data. (US-15 AC2, v2)
20. The system shall show whether each dish is vegetarian wherever a dish is returned, including the menu.
    (US-15 AC3, v2)
21. Customers can filter the menu to vegetarian dishes only, alone or together with the other filters.
    (US-15 AC3, v2)

## Design Goals

### Ranked goals

1. **DG-001 Past orders are unaffected by menu changes.** Nothing in this feature can reach into an order;
   orders keep their own copies (spec 004).
2. **DG-002 Editing one dish touches one dish.** Menu writes load and save a single dish.
3. **DG-003 Same rules everywhere.** Add and edit share one set of limits, declared once on the `Dish` type.

### Trade-offs accepted

- DG-001: a dish name appears in two places (the dish and each order line that copied it). That is
  deliberate; the copy is the financial record.
- DG-002: "a dish belongs to an existing restaurant" is checked by the handler before the dish is created,
  not by a single aggregate.
- DG-003: validators and domain guards both check the limits (platform DG-001 trade-off).

### Non-goals

- Bulk menu import.
- Price history.

### Decision heuristics

- A dish is always addressed through its restaurant (`/restaurants/{restaurantId}/dishes/{dishId}`); a dish
  that exists under another restaurant is reported as not found, never edited.
- Availability changes are idempotent, like restaurant status.
- A field added after Sprint 1 must not change the meaning of a request written for Sprint 1: leaving it out
  either keeps the old behaviour (add: not vegetarian) or leaves stored data alone (edit). (v2)

## Constraints

- Prices in INR, two decimals, `0 < price <= 10000` (assignment validation table).
- Lists are paged (platform FR-4 to FR-6).
- From v2, Sprint 1 counts as live in production: the schema changes through a new migration that upgrades
  existing rows in place; the database is never recreated (brief, section 5).

## Decision Records

**DR-001 Dish is its own aggregate root.** It references its restaurant by id. No rule spans several dishes
(no unique names, no menu size limit), so a menu aggregate would protect nothing while forcing the whole menu
to load for every edit. Orders also need to look up dishes individually. Rejected: `Restaurant` or `Menu`
owning a dish collection.

**DR-002 Edit is a full replacement with `PUT`.** The manager sends name, description, price and category
together, and the same validator rules as add apply. A missing description clears it. The vegetarian flag
added in v2 is the one exception (DR-008). Rejected: `PATCH`
with optional fields (more branches to validate, and the story lists all four fields together).

**DR-003 Availability set with `PUT /availability`.** Same pattern as restaurant status: `{ "isAvailable": false }`,
idempotent, maps to `MarkAvailable()`/`MarkUnavailable()`.

**DR-004 Category stored as text.** Values like `MainCourse` are stored as `varchar(20)` via an EF Core value
converter. Readable in SQL, and adding a category never renumbers existing rows. Rejected: integer column
(meaningless in SQL, fragile if the enum is reordered); a PostgreSQL enum type (every change needs a
migration with `ALTER TYPE`).

**DR-005 Database check on price.** A `CHECK (price > 0 AND price <= 10000)` constraint backs up the
validator and domain guard, so no write path can store an out-of-range price.

**DR-006 Prices with more than two decimals are rounded, not rejected.** The brief says amounts are
accurate to two decimal places. A price like `99.999` is stored as `100.00`, using the same rounding as
every other amount (`Money`, half away from zero), and the response shows the stored price so the manager
can see it. The ₹0 and ₹10,000 limits apply to the rounded value, so `0.004` is rejected and `10000.004` is
accepted as `10000.00`. Rejected: returning `400` for extra decimals (stricter, but fails requests that
have an obvious meaning).

**DR-007 A GET endpoint for a single dish.** Not in a story, but it gives the `201` response a real
`Location` to point to.

**DR-008 `isVegetarian` is optional; on edit a missing value keeps the current one (v2).** Clients written
for Sprint 1 do not know the field. On add, leaving it out means not vegetarian, which is what such a client
would expect. On edit, leaving it out keeps the stored value, so an older client that changes a price cannot
silently remove the mark a newer client set. Decided in review on 2026-12-19. Rejected: a missing value
means false on edit too (consistent with the description, but older clients would wipe the flag); making
the field required (every request from an older client would fail with `400`).

**DR-009 A non-null column with a default of false (v2).** The migration adds
`is_vegetarian boolean NOT NULL DEFAULT FALSE`, which gives every existing row `false` in the same statement
and touches no other column (US-15 AC2). Rejected: a nullable column (a third state, "unknown", that the
story rules out by saying old dishes count as not vegetarian); a separate backfill step (the default already
does it).

**DR-010 Sample data marks its vegetarian dishes (v2).** A fresh database gets realistic flags (Paneer
Tikka yes, Butter Chicken no) so the new filter has something to show. An upgraded database keeps `false`
for its existing dishes, as US-15 AC2 requires: the seeder only runs on an empty database.

**DR-011 An upgrade test proves existing data survives (v2).** An integration test migrates an empty database
to the last Sprint 1 migration, inserts Sprint 1 rows with plain SQL, applies the remaining migrations and
checks every row. It is the only test of the "upgrade, never recreate" rule; the other tests start from the
latest schema. Rejected: relying on reading the migration code (that does not prove the data is kept).

## Technical Design

### API endpoints

| Method | Route | Body / query | Success | Errors |
| --- | --- | --- | --- | --- |
| POST | `/api/restaurants/{restaurantId}/dishes` | `DishRequest` | `201` `DishDto`, `Location` | 400, 404 |
| GET | `/api/restaurants/{restaurantId}/dishes/{dishId}` | | `200` `DishDto` | 404 |
| PUT | `/api/restaurants/{restaurantId}/dishes/{dishId}` | `DishRequest` | `200` `DishDto` | 400, 404 |
| PUT | `/api/restaurants/{restaurantId}/dishes/{dishId}/availability` | `SetDishAvailabilityRequest` | `200` `DishDto` | 400, 404 |
| GET | `/api/restaurants/{restaurantId}/dishes` | `category`, `maxPrice`, `availableOnly`, `vegetarianOnly` (v2), `sortBy`, `sortDirection`, `page`, `pageSize` | `200` `PagedResult<DishDto>` | 400, 404 |

### DTOs

```text
DishRequest                 { name: string, description: string?, price: decimal, category: string,
                              isVegetarian: bool? (v2) }
SetDishAvailabilityRequest  { isAvailable: bool }
DishDto                     { id, restaurantId, name, description?, price, category, isAvailable,
                              isVegetarian (v2) }
```

### Domain model

```text
DishCategory enum: Starter, MainCourse, Dessert, Beverage          (Domain/Dishes)

Dish : Entity
  const NameMaxLength = 100, DescriptionMaxLength = 500, MaxPrice = 10000
  RestaurantId: Guid, Name: string, Description: string?, Price: Money, Category: DishCategory, IsAvailable: bool,
  IsVegetarian: bool (v2)
  static Create(restaurantId, name, description, price, category, isVegetarian) -> Dish     available by default
  UpdateDetails(name, description, price, category, isVegetarian)
  MarkAvailable() / MarkUnavailable()                                         idempotent
  BelongsTo(restaurantId) -> bool

IDishRepository
  Task<Dish?> GetByIdAsync(Guid id, CancellationToken ct)
  Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)   used by spec 004
  void Add(Dish dish)
```

Guards: name required after trim and at most 100 characters; description trimmed, empty becomes `null`, at
most 500 characters; price rounded by `Money.Of`, then greater than 0 and at most 10000; category is a
defined value. The domain always receives a definite vegetarian flag: the handlers turn a missing value into
`false` (add) or the dish's current flag (edit), because that is a rule about older clients, not about
dishes.

### Database

```mermaid
erDiagram
  restaurants ||--o{ dishes : "has menu"
  dishes {
    uuid id PK
    uuid restaurant_id FK "not null, on delete restrict"
    varchar(100) name "not null"
    varchar(500) description "null"
    numeric price "numeric(10,2), not null, check 0 < price <= 10000"
    varchar(20) category "not null"
    boolean is_available "not null"
    boolean is_vegetarian "not null, default false (v2)"
  }
```

Index `ix_dishes_restaurant_id_name` on `(restaurant_id, name)`: serves menu browsing (always filtered by
restaurant, default sort by name) and the available-dish count in spec 001. Migrations: `AddDishes` (v1),
`AddDishVegetarianFlag` (v2). No index on `is_vegetarian`: the filter always runs inside one restaurant's
menu, which the existing index already narrows to a few dozen rows.

### Validation rules

| Request | Rule | Message |
| --- | --- | --- |
| Add / edit | `name` not empty after trim, at most 100 | "Name is required." / "Name must be at most 100 characters." |
| Add / edit | `description` at most 500 | "Description must be at most 500 characters." |
| Add / edit | `price` present | "Price is required." |
| Add / edit | `price` rounded to 2 decimals is > 0 and <= 10000 | "Price must be greater than 0 and at most 10000." |
| Add / edit | `category` present | "Category is required." |
| Add / edit | `category` a category name, any letter case | "Category must be one of: Starter, MainCourse, Dessert, Beverage." |
| Availability | `isAvailable` present | "isAvailable is required." |
| Browse | `category` defined value if given | as above |
| Browse | `maxPrice` > 0 if given | "maxPrice must be greater than 0." |
| Browse | `sortBy` empty or `price` / `name` (any case) | "sortBy must be one of: name, price." |
| Browse | `sortDirection` empty or `asc` / `desc` | "sortDirection must be one of: asc, desc." |
| Browse | paging rules from platform spec | |

`isVegetarian` and `vegetarianOnly` are optional booleans. A value that is not a boolean fails JSON or query
binding with `400`, like `isAvailable`; there is no further rule. (v2)

### Commands and queries

| Use case | Type | Handler location | Notes |
| --- | --- | --- | --- |
| `AddDishCommand(RestaurantId, Name, Description, Price, Category, IsVegetarian)` → `DishDto` | command | Application/Dishes | 404 if restaurant missing; `Dish.Create` with `IsVegetarian ?? false`; save |
| `UpdateDishCommand(RestaurantId, DishId, Name, Description, Price, Category, IsVegetarian)` → `DishDto` | command | Application/Dishes | 404 if dish missing or `!BelongsTo`; `UpdateDetails` with `IsVegetarian ?? dish.IsVegetarian`; save |
| `SetDishAvailabilityCommand(RestaurantId, DishId, IsAvailable)` → `DishDto` | command | Application/Dishes | 404 rules as above |
| `GetDishQuery(RestaurantId, DishId)` → `DishDto` | query | Infrastructure/Dishes | 404 if not found under that restaurant |
| `BrowseMenuQuery(RestaurantId, Category, MaxPrice, AvailableOnly, VegetarianOnly, SortBy, SortDirection, Page, PageSize)` → `PagedResult<DishDto>` | query | Infrastructure/Dishes | 404 if restaurant missing; filters; sort + id tie-break; `ToPagedResultAsync` |

### Unit tests (`tests/QuickBite.UnitTests/Dishes/`)

- `DishTests`: create available by default, trims, empty description becomes null, price rounded to two
  decimals; every guard rejects bad input; `UpdateDetails` applies the same guards; availability toggles are
  idempotent; `BelongsTo`; (v2) the vegetarian flag is stored on create and replaced on edit, and a
  rejected edit leaves it unchanged.
- Validator tests for `AddDishCommand`, `UpdateDishCommand`, `SetDishAvailabilityCommand`, `BrowseMenuQuery`:
  each rule, including the price boundaries 0, 0.004, 0.005, 0.01, 10000, 10000.004, 10000.005 and 10000.01.
- Handler tests: happy paths; restaurant missing; dish missing; dish under another restaurant; (v2) add
  without the flag gives `false`, edit without the flag keeps `true`, edit with `false` clears it.

### Integration tests (`tests/QuickBite.IntegrationTests/Dishes/`)

- `AddDishTests`: `201` + `Location`; available by default; `99.999` stored and returned as `100.00`; `400`
  cases; unknown restaurant `404`.
- `UpdateDishTests`: values replaced; `400` cases; unknown dish and wrong restaurant `404`.
- `SetDishAvailabilityTests`: toggle both ways; idempotent; `404` cases.
- `BrowseMenuTests`: each filter alone and combined; each sort both ways; invalid sort `400`; paging totals;
  unknown restaurant `404`; (v2) `vegetarianOnly` alone and with `availableOnly` and `maxPrice`; every
  dish in a response carries `isVegetarian`.
- (v2) `AddDishTests` and `UpdateDishTests`: the flag is returned; an add without it gives `false`; an
  edit without it keeps `true`; an edit with `false` clears it.
- (v2) `Common/MigrationUpgradeTests`: a database at the last Sprint 1 migration with dishes in it is
  upgraded; every dish keeps its data and reads as not vegetarian.
- Editing a dish after it was ordered leaves the order's copy unchanged (in spec 004's tests).
