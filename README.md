# QuickBite

A backend API for a food-ordering platform. Restaurants publish menus, customers browse them and place
orders, and restaurants move each order through its lifecycle. Built with .NET 10, ASP.NET Core, EF Core 10
and PostgreSQL 17. All 16 user stories (US-01 to US-16) are implemented.

The brief puts a user interface out of scope. The small React web app in [`web/`](web/README.md) is an optional
extra for the demo; the API, its tests and the `.http` file do not depend on it.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (any 10.0.1xx or later feature band)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), running

## Run the API

From a fresh clone there are two ways to run it. Both apply the database migrations and load the sample
data on startup, so there is nothing to set up by hand.

**Everything in Docker**

```bash
docker compose up --build
```

The API listens on <http://localhost:8080>. Open <http://localhost:8080/swagger> (Swagger UI) or
<http://localhost:8080/scalar> (Scalar) for interactive API docs. The web app is at <http://localhost:3000>.

**Database in Docker, API on your machine** (better for debugging)

```bash
docker compose up -d db
dotnet run --project src/QuickBite.Api
```

The API listens on <http://localhost:5080>, with docs at <http://localhost:5080/swagger> and
<http://localhost:5080/scalar>.

To run the web app against an API on your machine, see [`web/README.md`](web/README.md).

To start again with an empty database, run `docker compose down -v`. The next start recreates and reseeds it.

**Ports or password already taken?** Copy `.env.example` to `.env` (git-ignored) and change `POSTGRES_PORT`,
`API_PORT`, `WEB_PORT` or the database settings; `docker compose` reads it automatically. If you then run
the API with `dotnet run`, set `ConnectionStrings__QuickBite` to match, because `appsettings.Development.json`
assumes the defaults.

### Try it

[`src/QuickBite.Api/QuickBite.Api.http`](src/QuickBite.Api/QuickBite.Api.http) exercises every user story,
including the failure cases. Open it in Visual Studio, or in VS Code with the REST Client extension, and run
the requests from top to bottom: later requests reuse ids captured from earlier responses. Set `@baseUrl`
to port 8080 if the API runs in Docker.

### Endpoints

| Story | Request |
| --- | --- |
| US-01 Onboard a restaurant | `POST /api/restaurants` |
| US-02 Browse restaurants | `GET /api/restaurants` |
| US-03 View a restaurant | `GET /api/restaurants/{restaurantId}` |
| US-04 Open or close a restaurant | `PUT /api/restaurants/{restaurantId}/status` |
| US-05, US-15 Add a dish | `POST /api/restaurants/{restaurantId}/dishes` |
| US-06, US-15 Edit a dish | `PUT /api/restaurants/{restaurantId}/dishes/{dishId}` |
| US-07 Take a dish off sale | `PUT /api/restaurants/{restaurantId}/dishes/{dishId}/availability` |
| US-08, US-15 Browse a menu | `GET /api/restaurants/{restaurantId}/dishes` |
| US-09 Sign up | `POST /api/customers` |
| US-10 Place an order | `POST /api/orders` |
| US-11, US-16 View an order | `GET /api/orders/{orderId}` |
| US-12 Order history | `GET /api/customers/{customerId}/orders` |
| US-13 Move an order forward | `PUT /api/orders/{orderId}/status` |
| US-14, US-16 Cancel an order | `POST /api/orders/{orderId}/cancel` |

Beyond the stories: `GET` one dish, `GET` one customer, `GET /api/customers` (find customers by name or email),
`GET /api/restaurants/{restaurantId}/orders` (a restaurant's incoming orders) and `GET /health`.

## Run the tests

Docker must be running: the integration tests start their own throwaway PostgreSQL container with
Testcontainers, so they never touch the database used by the running API.

```bash
dotnet test                                        # all tests
dotnet test --project tests/QuickBite.UnitTests    # unit tests only, no Docker needed
```

### Coverage

```bash
dotnet tool restore
dotnet run build/coverage.cs
```

This runs both test projects with coverage, merges the results and fails if line or branch coverage is
below 100%. The HTML report is written to `coverage/report/index.html`. CI runs the same command on every
push and pull request.

## Sample data

| Restaurant | City | Open | Dishes |
| --- | --- | --- | --- |
| Saffron Table | Bengaluru | yes | 6 (Rogan Josh unavailable) |
| Idli & Co | Bengaluru | yes | 6 (Ven Pongal unavailable) |
| Konkan Kitchen | Mumbai | yes | 6 (Crab Masala unavailable) |
| Vada Pav Street | Mumbai | no | 5 (Cutting Chai unavailable) |
| Tandoor Trail | Delhi | yes | 6 (Seekh Kebab unavailable) |
| Chaat Corner | Delhi | no | 5 (Dahi Bhalla unavailable) |

26 of the 34 dishes are marked vegetarian; the eight meat and fish dishes are not. Sample data is only
loaded into an empty database. A database that was created before vegetarian dishes existed keeps every
older dish as not vegetarian, as US-15 requires.

| Customer | Email | Phone |
| --- | --- | --- |
| Priya Sharma | priya.sharma@example.com | 9876543210 |
| Rahul Verma | rahul.verma@example.com | 9876543211 |
| Ananya Iyer | ananya.iyer@example.com | 9876543212 |

Saffron Table's prices make each of the brief's delivery fee examples a single order (fee 40 below a
subtotal of 500, free from 500):

| Order | Subtotal | Delivery fee | Total |
| --- | --- | --- | --- |
| 2 x Paneer Tikka (160.00) | 320.00 | 40.00 | 360.00 |
| Veg Biryani (249.99) + Butter Chicken (250.00) | 499.99 | 40.00 | 539.99 |
| 2 x Butter Chicken (250.00) | 500.00 | 0.00 | 500.00 |

Four orders are seeded, one in each of four statuses, so order history and a restaurant's incoming orders
have something to show straight away. They are placed through the domain with the configured delivery fee:

| Customer | Restaurant | Dishes | Total | Status |
| --- | --- | --- | --- | --- |
| Rahul Verma | Tandoor Trail | Dal Makhani, 2 x Butter Naan | 360.00 | Delivered (2 days ago) |
| Ananya Iyer | Idli & Co | 2 x Masala Dosa, 2 x Filter Coffee | 350.00 | Cancelled: "Ordered to the wrong address." |
| Rahul Verma | Saffron Table | Veg Biryani, Masala Chai | 329.99 | Preparing |
| Priya Sharma | Saffron Table | 2 x Butter Chicken | 500.00 (free delivery) | Placed |

Place more with the requests in the `.http` file, through Swagger UI or Scalar, or in the web app.

## Design

### The main parts

The solution follows Clean Architecture. Dependencies point inwards only:

```text
Api  ──►  Application  ──►  Domain
 │             ▲
 └──►  Infrastructure
```

| Project | What it holds | Depends on |
| --- | --- | --- |
| `QuickBite.Domain` | Aggregates (`Restaurant`, `Dish`, `Customer`, `Order`), value objects (`Money`, `Email`, `PhoneNumber`) and the business rules. No framework code. | nothing |
| `QuickBite.Application` | One command or query per use case, its validator and (for commands) its handler. Repository and unit-of-work interfaces. | Domain |
| `QuickBite.Infrastructure` | EF Core and PostgreSQL: mappings, migrations, repositories, query handlers, sample data. | Application |
| `QuickBite.Api` | Thin controllers, the global exception handler, startup. | Application, Infrastructure |

**Why split it this way.** The rules that matter most (a closed restaurant takes no orders, prices have
two decimals and stay within limits, a dish under another restaurant is never edited) live in the domain,
where unit tests check them in milliseconds without a database. Use cases are small, separate classes, so
each story maps to one place in the code. Infrastructure can change, for example a different database,
without touching a rule.

Inside each project, code is grouped by feature (`Restaurants/`, `Dishes/`, `Customers/`, `Orders/`) rather than by technical kind,
so everything for one story sits together.

### Commands and queries

Writes and reads take different paths:

- **Commands** load an aggregate through a repository, call a method on it that enforces the rules, and
  save through `IUnitOfWork`.
- **Queries** skip the aggregates and project straight from EF Core into response DTOs, selecting only the
  columns they need. Their handlers live in Infrastructure because they are database code.

Both are plain interfaces (`ICommandHandler<TCommand, TResult>`, `IQueryHandler<TQuery, TResult>`). A
validation decorator wraps every handler, so no request reaches a handler without passing its
FluentValidation rules. This is a few dozen lines instead of a mediator library. It keeps the request path
easy to follow, and MediatR now needs a commercial licence for new versions.

### Errors

Controllers have no try/catch. Validation failures and domain exceptions bubble up to one
`IExceptionHandler`, which turns each into an RFC 9457 `application/problem+json` response:

| Status | When | Example |
| --- | --- | --- |
| 400 | The request itself is wrong; this can be told from the request alone. | Missing name, price of 0, unknown sort field, cancelling without a reason |
| 404 | The restaurant, dish, customer or order asked for does not exist. When placing an order, this covers the customer and restaurant ids in the body; an unknown dish there is a 422 with the other problem dishes. | Unknown restaurant id, editing a dish under another restaurant |
| 409 | The request conflicts with the current state. | An email that is already registered, cancelling an order that is already being prepared, skipping a status |
| 422 | The request is well formed, but a business rule blocks it once data is looked up. | Ordering from a closed restaurant, or a dish that is unavailable |
| 500 | Anything unexpected. The details are logged, not returned. | |

The brief only says "rejected" for some cases. The split between 400 and 422 above is the convention used
throughout: if the request alone shows the problem, it is a 400; if the problem only shows up after
looking at stored data, it is a 422.

A 400 lists every problem under `errors`, keyed by the JSON field. Cancelling without a reason:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "reason": ["Cancellation reason is required."] }
}
```

### Orders

- **An order keeps its own copy** of each dish's name and price, with the line totals, subtotal, delivery
  fee and total. Editing a dish, taking it off sale or closing the restaurant never changes a placed order.
  `Order` has no method that could change lines or amounts after placement.
- **Placement checks run in a fixed order**: the request shape (400), then the customer and restaurant
  exist (404), then the restaurant is open (422), then every dish exists, belongs to that restaurant and is
  available (422). Dish problems are all reported in one response, each with its reason.
- **Status moves one step at a time.** The manager sends the status the order should move to; a skip, a
  step back or a repeat is a 409 that names the allowed next status. A small transition table in `Order`
  is the only place that knows the sequence.
- **Cancelling has its own endpoint** because it is a different person with a different rule: only an
  order that is still `Placed` can be cancelled.
- **A cancellation needs a reason** of up to 250 characters. The reason and the time are stored on the order
  and shown in its details; both are `null` until the order is cancelled. The reason is checked before
  the order is looked up, like every other request field. It is free text from the customer, so it is
  never written to the logs.
- **Two changes at the same moment** (the manager starts preparing while the customer cancels) cannot both
  win. PostgreSQL's `xmin` column is the concurrency token, so the second save fails with a 409 instead
  of silently overwriting the first.
- **Placing an order and every status change** write a structured log entry with the order id and the old and
  new status as separate fields.

### Changes after release

Sprint 2 treats Sprint 1 as live in production, so its changes upgrade the existing database instead of
recreating it:

- **Each change is a new migration** that only adds to the schema. `AddDishVegetarianFlag` is a single
  `ALTER TABLE dishes ADD is_vegetarian boolean NOT NULL DEFAULT FALSE`, which marks every existing dish as
  not vegetarian in the same statement.
- **`AddOrderCancellationDetails` adds two nullable columns** and a check constraint, with no `UPDATE`.
  Orders cancelled in Sprint 1 stay cancelled with no reason and no time, because none was ever recorded.
- **Clients written for Sprint 1 keep working where the brief allows.** A dish added without
  `isVegetarian` is not vegetarian; an edit that leaves it out keeps the stored value, so an older client
  changing a price cannot remove the mark. Cancelling is the one exception: US-16 makes the reason
  required, so a Sprint 1 cancel with no body now gets a 400 that names the missing field.
- **An upgrade test proves it.** `MigrationUpgradeTests` migrates an empty database to the last Sprint 1
  migration, inserts Sprint 1 rows with plain SQL, applies the newer migrations and checks every row. It
  also cancels a Sprint 1 order after the upgrade, to show the new constraint accepts it.

### Other decisions

- **Money** is a value object with exactly two decimals, rounded half away from zero. Dish prices with
  more decimals are rounded, not rejected (99.999 becomes 100.00), and the limits apply to the rounded value.
- **Ids** are version 7 GUIDs, created in the domain. They sort by creation time, which keeps database
  indexes compact.
- **Dish categories and order statuses** are stored as text (`MainCourse`, `OutForDelivery`), so the
  database is readable and adding a value never renumbers rows. The API also reads and writes them as
  names, in any letter case on input.
- **Lists** all return a `PagedResult<T>` (`items`, `page`, `pageSize`, `totalCount`, `totalPages`),
  built by one `ToPagedResultAsync` extension. Sorting always ends with a tie-break on id, so pages never
  overlap.
- **Time** comes from an injected `TimeProvider`, so tests control the clock.

The full requirements, decision records and implementation plans are in [`docs/specs`](docs/specs) and
[`docs/plans`](docs/plans). A 15-minute demo script with likely reviewer questions is in
[`docs/DEMO.md`](docs/DEMO.md).

## Configuration

| Key | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings:QuickBite` | local Docker database in Development | PostgreSQL connection |
| `Database:ApplyMigrationsOnStartup` | `false` (`true` in Development and Docker) | Apply EF Core migrations at startup |
| `Database:SeedSampleData` | `false` (`true` in Development and Docker) | Load sample data into an empty database |
| `OpenApi:Enabled` | `false` (`true` in Development and Docker) | Serve `/openapi/v1.json`, `/swagger` and `/scalar` |
| `DeliveryFee:Fee` | `40.00` | Fee charged when the dishes subtotal is below the threshold |
| `DeliveryFee:FreeDeliveryThreshold` | `500.00` | Subtotal from which delivery is free |

A negative delivery fee or threshold stops the API at startup, so a bad setting cannot reach an order.

## Project layout

```text
src/
  QuickBite.Domain/            aggregates, value objects, domain exceptions
  QuickBite.Application/       commands, queries, validators, handlers
  QuickBite.Infrastructure/    EF Core, migrations, repositories, query handlers, seeding
  QuickBite.Api/               controllers, exception handler, Program.cs, .http file
tests/
  QuickBite.UnitTests/         domain, validators, handlers, exception mapping
  QuickBite.IntegrationTests/  HTTP tests against a real PostgreSQL in a container
build/coverage.cs              coverage gate (run with dotnet run)
web/                           React web app that uses the API (Vite, TypeScript)
docs/specs, docs/plans         requirements and implementation plans
docs/DEMO.md                   demo script and likely reviewer questions
```
