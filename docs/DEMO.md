# QuickBite: 15-minute demo script

A run sheet for the demo and code walkthrough. Rehearse it once, end to end, with a timer.

## The day before

1. Run every test with the coverage gate: `dotnet run build/coverage.cs`. All tests pass and line and branch
   coverage are 100%. Docker must be running (the integration tests start PostgreSQL with Testcontainers).
2. Rehearse once from a **fresh database**, the way a reviewer would clone it:
   ```bash
   docker compose down -v          # wipes the local database; sample data comes back on start
   docker compose up --build
   ```
   The API log shows the migrations being applied. One `fail` line about `__EFMigrationsHistory` on the very
   first start is harmless: EF checks for its history table before creating it. Be ready to say so.
3. If a port is taken, copy `.env.example` to `.env` and change `POSTGRES_PORT`, `API_PORT` or `WEB_PORT`.
4. Open `src/QuickBite.Api/QuickBite.Api.http` in Visual Studio, or in VS Code with the REST Client extension
   (by Huachao Mao). Check `@baseUrl` points at the API (8080 in Docker, 5080 with `dotnet run`).
5. Open these files in tabs, in this order, so the walkthrough is click, click, click:
   - `src/QuickBite.Domain/Orders/Order.cs`
   - `src/QuickBite.Application/Orders/PlaceOrder/PlaceOrderCommand.cs`
   - `src/QuickBite.Api/Common/GlobalExceptionHandler.cs`
   - `src/QuickBite.Infrastructure/Orders/OrderConfiguration.cs`
   - `tests/QuickBite.IntegrationTests/Orders/PlaceOrderTests.cs`
   - `src/QuickBite.Infrastructure/Persistence/Migrations/20261219093253_AddOrderCancellationDetails.cs`
   - `tests/QuickBite.IntegrationTests/Common/MigrationUpgradeTests.cs`
6. Make the editor font large and close everything else.

## Just before (5 minutes)

- `docker compose up -d`, then check <http://localhost:8080/health>, <http://localhost:8080/swagger> and
  <http://localhost:3000> all load.
- Keep a terminal with `docker compose logs -f api` visible: the log lines are part of the demo.

## The 15 minutes

### 0:00–2:00 · What it is and how it is built

Say: "QuickBite is the backend for a food-ordering platform: 16 user stories over two sprints, plus a small
React app that uses it."

Show the folders under `src/` and give each one sentence:

- **Domain**: the business rules. An order's price snapshot, its money and its status order. No EF, no HTTP.
- **Application**: commands with their validators and handlers. Every handler is wrapped in validation.
- **Infrastructure**: EF Core and PostgreSQL. The DbContext, mappings, migrations, repositories, and the
  query handlers that read straight into response shapes.
- **Api**: thin controllers, one global exception handler, start-up.

Why: dependencies point inwards, so the rules are unit-tested without a database, and the database or the
web layer could change without touching them.

### 2:00–7:00 · Live run from the .http file

Click "Send Request" top to bottom. **Say the expected result before you click.**

1. **US-01** Onboard a restaurant → 201, starts closed. **US-04** Open it → 200.
2. **US-05** Add a dish → 201. **Price out of range and unknown category → 400**: every field error at once.
3. **US-09** Sign up → 201, email stored in lower case. **Same email as Priya Sharma, different case → 409**:
   "emails are unique whatever the case, and the database enforces it, not just the code".
4. **US-10** Place an order: 2 × 150 = 300, plus the ₹40 fee = 340. **4 × 150 = 600 → free delivery.**
   Point at the API log: `Order … placed by customer … total …`.
5. **US-10 The coffee is off sale and the other dish doesn't exist → 422**: both dishes are listed in
   `problemDishes`, not just the first. Then **closed restaurant → 422**.
   Say the rule: 400 if the request alone is wrong, 404 if something it names is missing, 422 if a business
   rule blocks it, 409 if it clashes with the current state.
6. **US-11** View the first order: the lines keep the price at the time of ordering.
7. **US-13** Kitchen starts the second order → 200. **US-14 Customer tries to cancel it now → 409.**
   **Skip straight to Delivered → 409.** Then out for delivery, delivered, and **any change after → 409**.
8. **US-16** Cancel without a reason → 400. Cancel the first order with a reason → 200, and the details show
   the reason and the time.

If you are behind, skip the 400 in step 2 and the "after Delivered" request in step 7.

### 7:00–11:00 · Code walkthrough

1. **`Order.cs`**: `Place` runs every rule and prices the order. Lines copy the dish name and price
   (`OrderLine.From`). The `NextStatus` table is the whole state machine; `AdvanceTo` refuses anything else.
   `Cancel` checks the reason before the status.
2. **`PlaceOrderCommand.cs`**: validator (400) → load customer and restaurant (404) → `Order.Place` (422)
   → save. The delivery fee comes from configuration, checked at start-up.
3. **`GlobalExceptionHandler.cs`**: one place maps exceptions to problem details. No try/catch in controllers.
4. **`OrderConfiguration.cs`**: the `xmin` concurrency token, `ON DELETE RESTRICT` so history can't be
   deleted, check constraints (`total = subtotal + delivery_fee`, quantity 1–10), indexes for history and
   the kitchen queue.
5. **`PlaceOrderTests.cs`**: real HTTP against real PostgreSQL in a container; the clock is controlled.

### 11:00–13:00 · Sprint 2: changing a live system

- Open **`AddOrderCancellationDetails`**: it only *adds* nullable columns. Orders cancelled in Sprint 1 never
  had a reason, and an order is a financial record, so nothing is back-filled with invented values.
  `AddDishVegetarianFlag` adds a `NOT NULL DEFAULT false` column, so every Sprint 1 dish becomes "not
  vegetarian" with no data lost.
- Open **`MigrationUpgradeTests.cs`**: it builds a database at the Sprint 1 schema, inserts Sprint 1 rows,
  applies the Sprint 2 migrations and checks every row survived, and that an old Placed order can now be
  cancelled with a reason.
- If there's time, show <http://localhost:3000>: log in as `rahul.verma@example.com` to see order history,
  or pick Saffron Table as a manager to see the kitchen queue built from the sample orders.

### 13:00–15:00 · Questions

See below.

## Questions you may get, with short answers

- **Why Testcontainers and not EF's in-memory provider?** The in-memory provider is not a relational
  database: no constraints, no transactions, different query translation. The unique email, the check
  constraints and the concurrency token can only be proven on real PostgreSQL.
- **Two people sign up with the same email at the same moment?** Both pass the "does it exist?" check, but
  the unique index lets only one insert succeed. `QuickBiteDbContext` turns that unique violation into the
  same 409 as the normal check.
- **Two managers move the same order at the same moment?** The `xmin` row version: the second save finds the
  row changed and gets a 409 instead of silently overwriting. `OrderConcurrencyTests` proves it.
- **Why `decimal` for money?** `double` can't store 0.1 exactly. Money is `numeric(10,2)` and wrapped in a
  `Money` value object that rounds once, the same way everywhere.
- **Why do order lines copy the dish name and price?** What a customer was charged must never change, even
  if the dish is edited later. Editing a dish never touches past orders.
- **Why is nothing ever deleted?** Order history is permanent. Dishes are taken off sale instead, and the
  database refuses to delete a customer, restaurant or dish that an order refers to.
- **Is viewing an order efficient?** A test counts the SQL commands: viewing an order runs exactly one query.
- **Why `TimeProvider` instead of `DateTime.Now`?** Tests set the clock, so times are checked exactly.
- **Where would authentication go?** Middleware and `[Authorize]` in the Api layer. The domain wouldn't
  change. Customer and restaurant ids in the URL would then be checked against the signed-in user.
- **Why GET with query parameters for browsing, not POST?** Reads should be safe, cacheable and linkable.
  Six flat, optional filters fit comfortably in a URL.
- **Why is cancel its own endpoint instead of a status?** It has its own rule (only while Placed) and its
  own data (a reason). Sending `Cancelled` to the status endpoint is a 409.

## If something goes wrong

- **A port is in use**: another program has it. Set another port in `.env` (see `.env.example`).
- **Database connection refused**: Docker Desktop isn't running, or the `db` container stopped. Run
  `docker compose up -d`.
- **A `.http` request says "variable not found"**: run the requests from the top; later ones reuse ids
  captured from earlier responses.
- **The live demo fails completely**: switch to the tests. They prove the same stories; walk through
  `PlaceOrderTests` and run it.
