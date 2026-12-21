# 001 Restaurants

## Overview

Restaurants are the businesses customers order from. A platform admin onboards a restaurant with a name
and a city, customers browse and view restaurants, and a restaurant manager opens or closes the restaurant
to control whether it takes new orders. Covers user stories US-01 to US-04 (Sprint 1, Part A).

## Changelog

| Version | Date       | Status  | Summary                                                    | Plan                                                                                                                       |
| ------- | ---------- | ------- | ---------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------- |
| v1      | 2026-12-19 | shipped | Onboard, browse, view, open and close restaurants (US-01–04) | [2026-12-19T1330--01-restaurant-onboarding-and-browsing](../../plans/001-restaurants/2026-12-19T1330--01-restaurant-onboarding-and-browsing.md) |

## Business Scope

- **Problem.** QuickBite lists restaurants across several cities. Customers need to find restaurants
  near them and see whether they are taking orders; managers need to stop orders arriving when they
  cannot fulfil them.
- **Stakeholders.** Platform admin (onboarding), customer (browsing), restaurant manager (open and close).
- **Success looks like.** A newly onboarded restaurant is visible straight away but takes no orders until
  its manager opens it; customers can narrow the list to their city and to open restaurants and page
  through it in a predictable order.

## Out of Scope

- Editing a restaurant's name or city. The epic says admins keep details up to date, but no story asks for
  it, so v1 does not build it.
- Removing a restaurant from the platform (no story; the database refuses deletes that would touch orders).
- Opening hours, addresses, cuisine types, search by text.
- Checking that the caller really is the restaurant's manager (authentication is out of scope).

## Functional Requirements

1. The platform admin can create a restaurant with a name (required, at most 100 characters) and a city
   (required, at most 100 characters). Leading and trailing spaces are trimmed. (US-01 AC1)
2. The system shall create every new restaurant as closed and record the date and time it joined. (US-01 AC2)
3. The system shall respond to a successful creation with `201 Created`, the created restaurant including
   its id, and a `Location` header pointing to the restaurant. (US-01 AC3)
4. Customers can list restaurants, optionally filtered by city (exact match, ignoring case) and/or by
   whether they are open. (US-02 AC1)
5. Customers can sort the list by name or by date joined, ascending or descending; the default is name
   ascending. (US-02 AC2)
6. The system shall reject a sort field other than `name` or `joinedAt`, or a sort direction other than
   `asc` or `desc`, with `400`. (US-02 AC2)
7. The system shall return the restaurant list one page at a time with the total number of matching
   restaurants and pages. (US-02 AC3)
8. Customers can view a restaurant's name, city, open status, date joined and the number of its dishes
   that are currently available. (US-03 AC1)
9. The system shall return `404` when the requested restaurant does not exist. (US-03 AC2)
10. The restaurant manager can mark the restaurant open or closed; setting the status it already has
    succeeds and changes nothing. (US-04 AC1)
11. The system shall keep closed restaurants in browsing results. (US-04 AC2)
12. The system shall leave orders already placed unchanged when a restaurant closes. (US-04 AC3)
13. The system shall return `404` when opening or closing a restaurant that does not exist.

## Design Goals

### Ranked goals

1. **DG-001 The open/closed rule has one owner.** Only the `Restaurant` aggregate decides whether it accepts
   orders, so the order feature asks the restaurant rather than reading a flag.
2. **DG-002 Predictable browsing.** The same request always returns the same page in the same order.
3. **DG-003 Small surface.** Build exactly what the stories need.

### Trade-offs accepted

- DG-001: the order feature depends on a `Restaurant` method instead of a cheap boolean column check.
- DG-002: every sort adds `id` as a tie-breaker, so two restaurants with the same name stay in a fixed order.
- DG-003: no edit endpoint even though the epic hints at one; easy to add later as v2.

### Non-goals

- Fuzzy or partial city search.
- Real-time updates when a restaurant opens or closes.

### Decision heuristics

- City filtering compares trimmed values without regard to case; stored cities keep the casing they were
  created with.
- Status changes are idempotent: repeating one returns `200` with the current state, not an error.

## Constraints

- Lists are paged (platform FR-4 to FR-6).
- Error codes follow the assignment's table: `400` invalid request, `404` unknown restaurant.

## Decision Records

**DR-001 Restaurant is a small aggregate without dishes.** `Restaurant` holds name, city, open flag and
join time. Dishes are a separate aggregate (spec 002) that references the restaurant by id. Loading a
restaurant to open it, or to check it is open while placing an order, never loads its menu. Rejected:
`Restaurant` owning a `Dishes` collection (every menu edit would load and save the whole menu).

**DR-002 Open status set with `PUT /status`.** The manager sends the desired state, `{ "isOpen": true }`. The
call is idempotent and maps to `Open()` or `Close()` on the aggregate. Rejected: separate `POST /open` and
`POST /close` endpoints (two endpoints for one boolean); `PATCH` on the whole restaurant (implies other
fields are editable).

**DR-003 Sort parameters are validated strings.** `sortBy` and `sortDirection` are bound as strings and
checked by the query validator against an allow-list, so a bad value gets a clear message ("sortBy must be
one of: name, joinedAt"). Rejected: binding to enums (the model binder's message is vague, and numeric
values slip through).

**DR-004 No index on city yet.** The city filter compares lower-cased values, which a plain index would not
serve. With tens or hundreds of restaurants a scan is cheap; an expression index on `lower(city)` can be
added in a later migration if needed.

**DR-005 Create and status change return the restaurant without its dish count.** Building the response from
the aggregate already in memory avoids a second query. The details endpoint (FR-8) is the one that
counts available dishes.

## Technical Design

### API endpoints

| Method | Route | Body / query | Success | Errors |
| --- | --- | --- | --- | --- |
| POST | `/api/restaurants` | `CreateRestaurantRequest` | `201` `RestaurantDto`, `Location: /api/restaurants/{id}` | 400 |
| GET | `/api/restaurants` | `city`, `isOpen`, `sortBy`, `sortDirection`, `page`, `pageSize` | `200` `PagedResult<RestaurantDto>` | 400 |
| GET | `/api/restaurants/{restaurantId}` | | `200` `RestaurantDetailsDto` | 404 |
| PUT | `/api/restaurants/{restaurantId}/status` | `SetRestaurantStatusRequest` | `200` `RestaurantDto` | 400, 404 |

### DTOs

```text
CreateRestaurantRequest     { name: string, city: string }
SetRestaurantStatusRequest  { isOpen: bool }
RestaurantDto               { id: guid, name: string, city: string, isOpen: bool, joinedAt: datetime }
RestaurantDetailsDto        { id, name, city, isOpen, joinedAt, availableDishCount: int }
```

`isOpen` in `SetRestaurantStatusRequest` is required; a missing value is a `400`.

### Domain model

```text
Restaurant : Entity                         (Domain/Restaurants)
  const NameMaxLength = 100, CityMaxLength = 100
  Name: string, City: string, IsOpen: bool, JoinedAt: DateTimeOffset
  static Create(name, city, joinedAt) -> Restaurant      trims; guards required and length; IsOpen = false
  Open()                                                 idempotent
  Close()                                                idempotent
  EnsureAcceptingOrders()                                throws RestaurantClosedException when closed

RestaurantClosedException : BusinessRuleViolationException   (422)   "Restaurant '{name}' is closed and is not accepting orders."
IRestaurantRepository
  Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken ct)
  void Add(Restaurant restaurant)
```

`EnsureAcceptingOrders` is used by order placement (spec 004).

### Database

```mermaid
erDiagram
  restaurants {
    uuid id PK
    varchar(100) name "not null"
    varchar(100) city "not null"
    boolean is_open "not null"
    timestamptz joined_at "not null"
  }
```

Migration: `AddRestaurants`.

### Validation rules

| Request | Rule | Message |
| --- | --- | --- |
| Create | `name` not empty after trim, at most 100 chars | "Name is required." / "Name must be at most 100 characters." |
| Create | `city` not empty after trim, at most 100 chars | "City is required." / "City must be at most 100 characters." |
| Browse | `sortBy` empty or one of `name`, `joinedAt` (any case) | "sortBy must be one of: name, joinedAt." |
| Browse | `sortDirection` empty or one of `asc`, `desc` (any case) | "sortDirection must be one of: asc, desc." |
| Browse | paging rules from platform spec | |
| Set status | `isOpen` present | "isOpen is required." |

### Commands and queries

| Use case | Type | Handler location | Notes |
| --- | --- | --- | --- |
| `CreateRestaurantCommand(Name, City)` → `RestaurantDto` | command | Application/Restaurants | `Restaurant.Create` with `TimeProvider` time; add; save |
| `SetRestaurantStatusCommand(RestaurantId, IsOpen)` → `RestaurantDto` | command | Application/Restaurants | 404 if missing; `Open()`/`Close()`; save |
| `BrowseRestaurantsQuery(City, IsOpen, SortBy, SortDirection, Page, PageSize)` → `PagedResult<RestaurantDto>` | query | Infrastructure/Restaurants | filter, sort + id tie-break, `ToPagedResultAsync` |
| `GetRestaurantDetailsQuery(RestaurantId)` → `RestaurantDetailsDto` | query | Infrastructure/Restaurants | single query with correlated count of available dishes; 404 if missing |

### Unit tests (`tests/QuickBite.UnitTests/Restaurants/`)

- `RestaurantTests`: create trims values, starts closed and records join time; empty, whitespace and
  over-long name or city rejected; `Open`/`Close` idempotent; `EnsureAcceptingOrders` throws only when closed.
- `CreateRestaurantCommandValidatorTests`, `BrowseRestaurantsQueryValidatorTests`,
  `SetRestaurantStatusCommandValidatorTests`: each rule, valid and invalid.
- `CreateRestaurantCommandHandlerTests`, `SetRestaurantStatusCommandHandlerTests`: happy path saves once
  and maps the DTO; unknown id throws `NotFoundException`.

### Integration tests (`tests/QuickBite.IntegrationTests/Restaurants/`)

- `CreateRestaurantTests`: `201` with `Location` and body; closed by default; invalid bodies give `400`.
- `BrowseRestaurantsTests`: city filter ignores case; open filter; both filters together; each sort field
  in both directions; invalid sort field and direction give `400`; paging totals; closed restaurants listed.
- `GetRestaurantDetailsTests`: available dish count ignores unavailable dishes; unknown id gives `404`.
- `SetRestaurantStatusTests`: open then close; repeating a status is a no-op; unknown id gives `404`;
  closing leaves an existing order unchanged (once spec 004 exists).
