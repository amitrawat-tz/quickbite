# 004 Orders

## Overview

An order is a customer's purchase from one restaurant: one or more dishes with quantities, priced at the
moment of ordering, plus a delivery fee. Once placed, an order is a financial record; what the customer was
charged never changes. The restaurant manager moves the order through preparation and delivery one step
at a time, and the customer can cancel it until preparation starts. Covers user stories US-10 to US-14
(Sprint 1, Part B) and, from v2, US-16: a cancellation must give a reason, which is stored with the time of
cancellation (Sprint 2).

## Changelog

| Version | Date       | Status  | Summary                                                              | Plan                                                                                                                    |
| ------- | ---------- | ------- | -------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------- |
| v3      | 2026-12-21 | shipped | A restaurant's incoming orders, filterable by status, newest or oldest first | — |
| v2      | 2026-12-19 | shipped | Cancellation needs a reason; reason and time stored and shown (US-16) | [2026-12-19T1630--02-cancellation-reason](../../plans/004-orders/2026-12-19T1630--02-cancellation-reason.md) |
| v1      | 2026-12-19 | shipped | Place, view, list, advance and cancel orders (US-10–14)              | [2026-12-19T1500--01-order-placement-and-lifecycle](../../plans/004-orders/2026-12-19T1500--01-order-placement-and-lifecycle.md) |

## Business Scope

- **Problem.** Customers need to order food and follow its progress; restaurants need to receive orders only
  for dishes they can make, and report progress; the business needs a permanent, accurate record of what
  each customer was charged.
- **Stakeholders.** Customer (places, views, lists, cancels), restaurant manager (moves orders forward and,
  from v2, learns why customers cancel), the business (financial record).
- **Success looks like.** Every saved order passed all the checks in Figure 1 of the brief, carries an exact
  copy of names and prices at order time, and follows the lifecycle in Figure 3 with no way to skip, reverse
  or reopen a status. From v2, every new cancellation records why and when it happened, and orders cancelled
  before v2 stay valid without that information.

## Out of Scope

- Reports or statistics over cancellation reasons; v2 stores the reason, no story asks for a report.
- Choosing a reason from a fixed list; the brief asks for free text of up to 250 characters.
- Payment, refunds, delivery partner assignment, notifications.
- Ownership checks: without authentication any caller can cancel or advance any order.
- Editing an order after it is placed (adding or removing dishes).
- Listing a restaurant's incoming orders (no story).

## Functional Requirements

1. A customer can place an order with one restaurant listing dishes and the quantity of each. (US-10 AC1)
2. The system shall reject an order with no dishes, more than 20 different dishes, or a quantity outside 1 to
   10 with `400`. (US-10 AC2)
3. The system shall reject an order that lists the same dish more than once with `400`. (US-10 AC3)
4. The system shall reject an order whose customer or restaurant does not exist with `404`. (US-10 AC4)
5. The system shall reject an order for a closed restaurant with `422` and a message saying the restaurant
   is closed. (US-10 AC5)
6. The system shall reject an order containing any dish that does not exist, belongs to another restaurant
   or is unavailable with `422`, listing every problem dish with its id, name (when known) and reason.
   (US-10 AC6)
7. The system shall store, for each dish in the order, the dish id, its name and price at the time of
   ordering, the quantity and the line total (price × quantity). (US-10 AC7)
8. The system shall charge the configured delivery fee when the dishes subtotal is below the configured
   free-delivery threshold, and no fee from the threshold upwards; defaults ₹40 and ₹500. (US-10 AC8)
9. The system shall store the dishes subtotal, the delivery fee and the total (subtotal + fee). (US-10 AC9)
10. The system shall give a new order the status `Placed` and record when it was placed. (US-10 AC10)
11. The system shall save nothing when any check fails.
12. The system shall respond to a successful order with `201 Created`, the full order details and a
    `Location` header pointing to the order.
13. The system shall write a structured log entry when an order is placed.
14. A customer can view an order's status, restaurant name, customer name, placed time, last status change
    time, every dish with quantity, unit price and line total, and the subtotal, delivery fee and total.
    (US-11 AC1)
15. The system shall return `404` when the requested order does not exist. (US-11 AC2)
16. The system shall load order details with a single database query. (US-11 AC3)
17. A customer can list their orders newest first, one page at a time. (US-12 AC1)
18. A customer can filter their order history by status. (US-12 AC2)
19. The system shall show, for each order in the history, the restaurant name, the number of different
    dishes, the total, the status and the placed time, without the dish list. (US-12 AC3)
20. The system shall return `404` for the history of a customer who does not exist and an empty page for a
    customer with no orders. (US-12 AC4)
21. The restaurant manager can move an order to the next status in the sequence
    `Placed → Preparing → OutForDelivery → Delivered`. (US-13 AC1)
22. The system shall reject a status change that skips a step, goes backwards or repeats the current status
    with `409`, naming the current status and the allowed next status. (US-13 AC2)
23. The system shall reject any status change on a `Delivered` or `Cancelled` order with `409`. (US-13 AC3)
24. The system shall record the time of the last status change. (US-13 AC4)
25. A customer can cancel an order while it is `Placed`; its status becomes `Cancelled`. (US-14 AC1)
26. The system shall reject cancelling an order in any other status with `409` and a message saying why.
    (US-14 AC2)
27. The system shall return `404` when advancing or cancelling an order that does not exist. (US-14 AC3)
28. The system shall write a structured log entry for every status change, including cancellation.
29. The system shall reject a status change or cancellation that races with another change to the same
    order with `409` instead of overwriting it.
30. The system shall keep an order's lines and amounts unchanged after placement, whatever happens later to
    the restaurant's prices, dish names or open status. (constraint; US-04 AC3, US-06 AC2)
31. The system shall require a reason of at most 250 characters to cancel an order, and reject a
    cancellation without one, or with only spaces, with `400`. (US-16 AC1, v2)
32. The system shall store the reason and the time of cancellation with the order. (US-16 AC2, v2)
33. The system shall show the reason and the cancellation time in the details of a cancelled order, and no
    values for an order that is not cancelled. (US-16 AC3, v2)
34. The system shall keep orders cancelled before v2 valid, with no reason and no cancellation time.
    (US-16 AC4, v2)
35. The restaurant manager can list the restaurant's orders one page at a time, newest first by default or
    oldest first with `sortDirection=asc`, optionally filtered by status. Each row shows the customer's
    name, the number of dishes, the total, the status and when it was placed and last changed. An unknown
    restaurant is a `404`; a restaurant with no orders gets an empty list. (v3)

## Design Goals

### Ranked goals

1. **DG-001 The order is a correct, immutable financial record.** Amounts are computed once, inside the
   aggregate, from copied prices; nothing can change them afterwards.
2. **DG-002 The lifecycle cannot be bypassed.** Every status change goes through one method on `Order` that
   knows the allowed transitions.
3. **DG-003 Checks give precise feedback.** Request-shape problems are `400` with field errors; rule
   problems are `422` naming every bad dish at once, not just the first.
4. **DG-004 Reads are cheap.** Order details in one query, history without loading lines.

### Trade-offs accepted

- DG-001: dish names and prices are stored twice (dish and order line). Correct by design.
- DG-002: the manager endpoint receives a target status, so the client must know the next step; the server
  stays the only judge of whether that step is allowed.
- DG-003: the domain collects all dish problems before throwing, a little more code than failing fast.
- DG-004: history shows `dishCount` from a SQL count over lines, computed per request.

### Non-goals

- Event sourcing or a status history table (only the last change time is required).
- Real-time status push to customers.

### Decision heuristics

- Pricing and lifecycle rules live in `Order`; handlers never compute money or compare statuses.
- When several checks fail, return the earliest in this order: request shape (400), existence (404),
  restaurant closed (422), dish problems (422).
- Anything that would change an order's lines or amounts after placement is refused at design time: there is
  simply no method for it.
- Cancellation details exist only on cancelled orders, and an order cancelled from v2 always has both. (v2)

## Constraints

- Delivery fee and threshold come from configuration (`DeliveryFee` section) with no code change needed.
- Money rules and paging from the platform spec.
- Error codes from the assignment's table, including the 400 / 422 split.
- From v2, Sprint 1 counts as live in production: the schema changes through a new migration applied to the
  existing database, which is never recreated (brief, section 5).

## Decision Records

**DR-001 Order is the aggregate root; order lines are owned by it.** Lines have no life outside their
order and are stored in `order_lines` with the composite key `(order_id, dish_id)`. That key also makes
"the same dish twice" impossible at the database level. In EF Core a line is a mapped entity, always loaded
with its order through `AutoInclude`, rather than an owned type: owned types cannot hold complex properties,
and `Money` is mapped as a complex type everywhere. Rejected: lines as a separate aggregate (lines must
never change independently of their order).

**DR-002 Snapshot name and price on each line.** `OrderLine` copies `Dish.Name` and `Dish.Price` when the
order is placed and stores the line total. Later dish edits cannot reach it. Rejected: reading names and
prices from `dishes` at display time (breaks the financial-record rule).

**DR-003 `Order.Place` does the checks and the pricing.** The handler loads the customer, the restaurant and
the requested dishes, then hands them to `Order.Place`, which asks the restaurant whether it accepts orders,
validates every dish, copies prices and computes subtotal, fee and total. The aggregate is never created
in an invalid state. Rejected: checks in the handler (business rules leak out of the domain and become
untestable without mocks).

**DR-004 Delivery fee as a domain policy fed from configuration.** `DeliveryFeePolicy(fee, threshold)` is a
small value object with `FeeFor(subtotal)`. The handler builds it from `IOptions<DeliveryFeeOptions>`, so the
domain knows the rule but not where the numbers come from. Options are validated at startup (both values
non-negative). Rejected: reading configuration inside the domain; hard-coding 40 and 500.

**DR-005 State machine inside `Order`, transitions in one table.** A private map holds the only forward
moves (`Placed → Preparing → OutForDelivery → Delivered`). `AdvanceTo(target)` checks the order is not
final and that `target` is exactly the next status; `Cancel()` checks the order is `Placed`. Rejected: a
state pattern with one class per status (five classes for four transitions); a smart-enum library (an
extra dependency for one enum).

**DR-006 Manager sends the target status.** `PUT /api/orders/{id}/status` with `{ "status": "Preparing" }`.
This makes "skipping" and "going backwards" real, testable requests that return `409` (US-13 AC2), and
retries are safe: a repeated request fails with a clear conflict instead of silently advancing twice. Rejected: `POST /advance` with no body (a retried request would skip a step).

**DR-007 Cancellation has its own endpoint.** `POST /api/orders/{id}/cancel`. Different actor, different
rule, and from v2 it takes a reason in its body. `PUT /status` with `Cancelled` is refused with `409` because
`Cancelled` is never the next forward step.

**DR-008 Dishes that do not exist are a `422`, not a `404`.** The assignment's `404` covers the
restaurant, customer or order asked for. A dish id in the body that matches no dish is a problem dish
(reason `NotFound`), reported in the same list as dishes from another restaurant or unavailable dishes, so
the customer sees every problem in one response.

**DR-009 Optimistic concurrency with PostgreSQL `xmin`.** The orders table's system column `xmin` is mapped
as a concurrency token (shadow property, so the domain does not see it). If a cancel and an advance race,
the second save fails and becomes `ConcurrencyConflictException` (`409`). Rejected: no concurrency control
(last write wins: an order could end up `Cancelled` after the kitchen started); pessimistic row locks (hold
locks across the request).

**DR-010 Customer and restaurant names are joined at read time, not copied.** The financial rule covers
what was charged (dish names, prices, amounts). Restaurant and customer names cannot be edited (no story),
and the restrict foreign keys keep both rows forever.

**DR-011 Order history counts different dishes.** `dishCount` is the number of order lines (different
dishes), matching the brief's "1 to 20 different dishes" wording, not the sum of quantities.

**DR-012 The reason travels in the cancel request body (v2).** `POST /api/orders/{id}/cancel` with
`{ "reason": "..." }`. The reason is trimmed; spaces only count as missing. The body is optional when the
request is bound, so a request with no body, as a Sprint 1 client sends it, gets the validator's
"Cancellation reason is required." instead of the framework's generic empty-body error. Rejected: a required
body (a different, less helpful `400` for the same mistake); a query string parameter (free text of up to
250 characters belongs in the body).

**DR-013 `Order.Cancel` takes the reason (v2).** `Cancel(reason, cancelledAt)` guards the reason itself,
so no code path can cancel an order without one; the old form without a reason is removed. Rejected: a
separate method to record the reason (an order could then be cancelled without one).

**DR-014 The cancellation time has its own field (v2).** For an order cancelled from v2, `CancelledAt`
equals `StatusChangedAt`. They are still kept apart: `StatusChangedAt` means "last status change" for every
order, while `CancelledAt` answers US-16 AC2 directly and stays empty for orders cancelled before v2 (AC4).
Rejected: reading the cancellation time from `StatusChangedAt` (old cancelled orders would then show a time,
which AC4 rules out).

**DR-015 Two nullable columns, no backfill (v2).** The migration adds `cancellation_reason varchar(250)` and
`cancelled_at timestamptz`, both nullable. Existing rows get `NULL`, which is exactly what AC4 asks for. The
check constraint `ck_orders_cancellation_details` allows the values only on a cancelled order and requires
both or neither. Rejected: copying `status_changed_at` into `cancelled_at` for old cancelled orders (AC4);
a separate cancellations table (one-to-one data that belongs to the order).

**DR-016 The reason is not logged (v2).** It is free text written by the customer and may contain personal
details. The status-change log entry stays as in v1; the reason is in the database for anyone who needs
it. Rejected: adding it to the log entry.

**DR-017 The cancel response stays `OrderStatusDto` (v2).** It is shared with the status endpoint and already
confirms the new status and time. The reason and time are shown in the order details (US-16 AC3). Rejected:
a separate response type for cancellation.

## Technical Design

### API endpoints

| Method | Route | Body / query | Success | Errors |
| --- | --- | --- | --- | --- |
| POST | `/api/orders` | `PlaceOrderRequest` | `201` `OrderDetailsDto`, `Location: /api/orders/{id}` | 400, 404, 422 |
| GET | `/api/orders/{orderId}` | | `200` `OrderDetailsDto` | 404 |
| GET | `/api/customers/{customerId}/orders` | `status`, `page`, `pageSize` | `200` `PagedResult<OrderSummaryDto>` | 400, 404 |
| GET | `/api/restaurants/{restaurantId}/orders` | `status`, `sortDirection`, `page`, `pageSize` (v3) | `200` `PagedResult<RestaurantOrderSummaryDto>` | 400, 404 |
| PUT | `/api/orders/{orderId}/status` | `UpdateOrderStatusRequest` | `200` `OrderStatusDto` | 400, 404, 409 |
| POST | `/api/orders/{orderId}/cancel` | `CancelOrderRequest` (v2) | `200` `OrderStatusDto` | 400 (v2), 404, 409 |

### DTOs

```text
PlaceOrderRequest         { customerId: guid, restaurantId: guid, items: [ { dishId: guid, quantity: int } ] }
UpdateOrderStatusRequest  { status: OrderStatus }
CancelOrderRequest        { reason: string }                                              (v2)
OrderDetailsDto           { id, status, restaurantId, restaurantName, customerId, customerName,
                            placedAt, statusChangedAt,
                            lines: [ { dishId, dishName, unitPrice, quantity, lineTotal } ],
                            subtotal, deliveryFee, total,
                            cancellationReason?, cancelledAt? }                           (both v2)
OrderSummaryDto           { id, restaurantId, restaurantName, dishCount, total, status, placedAt }
RestaurantOrderSummaryDto { id, customerId, customerName, dishCount, total, status, placedAt,
                            statusChangedAt }                                             (v3)
OrderStatusDto            { id, status, statusChangedAt }
```

`422` for dish problems:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Some dishes cannot be ordered.",
  "status": 422,
  "detail": "2 of the requested dishes cannot be ordered from Saffron Table.",
  "problemDishes": [
    { "dishId": "0193...", "dishName": "Paneer Tikka", "reason": "Unavailable" },
    { "dishId": "0193...", "dishName": null, "reason": "NotFound" }
  ]
}
```

`409` for a status change:

```json
{
  "status": 409,
  "title": "Invalid order status change.",
  "detail": "Order cannot move from Placed to OutForDelivery. The next status is Preparing.",
  "currentStatus": "Placed",
  "allowedNextStatus": "Preparing"
}
```

### Domain model

```text
OrderStatus enum: Placed, Preparing, OutForDelivery, Delivered, Cancelled        (Domain/Orders)

OrderItem (readonly record struct)     DishId: Guid, Quantity: int                the requested item

OrderLine (part of the Order aggregate, identified by order and dish)
  DishId: Guid, DishName: string, UnitPrice: Money, Quantity: int, LineTotal: Money
  created only by Order.Place; LineTotal = UnitPrice × Quantity

DeliveryFeePolicy (value object)
  Fee: Money, FreeDeliveryThreshold: Money
  FeeFor(subtotal) -> Money           subtotal < threshold ? Fee : Money.Zero

Order : Entity (aggregate root)
  const MinLines = 1, MaxLines = 20, MinQuantity = 1, MaxQuantity = 10, CancellationReasonMaxLength = 250 (v2)
  CustomerId, RestaurantId, Status, Lines: IReadOnlyList<OrderLine>,
  Subtotal, DeliveryFee, Total: Money, PlacedAt, StatusChangedAt: DateTimeOffset,
  CancellationReason: string?, CancelledAt: DateTimeOffset? (v2; set only by Cancel)
  NextStatus table: Placed -> Preparing -> OutForDelivery -> Delivered; a status without an entry is final
  static Place(customerId, restaurant, items, dishes, deliveryFeePolicy, placedAt) -> Order
  AdvanceTo(target, changedAt)
  Cancel(reason, cancelledAt)          (v2: reason required, trimmed, at most 250 characters)

UnorderableDish (record)               DishId, DishName?, Reason: UnorderableReason (NotFound, DifferentRestaurant, Unavailable)
DishesNotOrderableException : BusinessRuleViolationException          (422)  Extensions: problemDishes
InvalidOrderStatusTransitionException : ConflictException             (409)  Extensions: currentStatus, allowedNextStatus
OrderNotCancellableException : ConflictException                      (409)  Extensions: currentStatus
  "Order cannot be cancelled because it is already Preparing. Orders can only be cancelled while Placed."

IOrderRepository
  Task<Order?> GetByIdAsync(Guid id, CancellationToken ct)          includes lines
  void Add(Order order)
```

`Order.Place` steps, in order:

1. Guard the item list: 1 to 20 items, quantities 1 to 10, no duplicate dish (`DomainValidationException`;
   the validator normally catches these first).
2. `restaurant.EnsureAcceptingOrders()` (`RestaurantClosedException`, 422).
3. For each item find the dish; collect `NotFound`, `DifferentRestaurant` or `Unavailable` problems; throw
   `DishesNotOrderableException` if any.
4. Create lines from the dish's current name and price.
5. Subtotal = sum of line totals; fee = `deliveryFeePolicy.FeeFor(subtotal)`; total = subtotal + fee.
6. Status `Placed`, `PlacedAt = StatusChangedAt = placedAt`.

### State machine

```mermaid
stateDiagram-v2
  [*] --> Placed: Order.Place (US-10)
  Placed --> Preparing: AdvanceTo (manager)
  Preparing --> OutForDelivery: AdvanceTo (manager)
  OutForDelivery --> Delivered: AdvanceTo (manager)
  Placed --> Cancelled: Cancel with reason (customer, US-14, US-16)
  Delivered --> [*]
  Cancelled --> [*]
```

Any other request is a `409`: skipping, going backwards, repeating the current status, `Cancelled` through
`AdvanceTo`, cancelling outside `Placed`, or any change from a final status.

### Placing an order

```mermaid
sequenceDiagram
  participant C as OrdersController
  participant V as ValidationDecorator
  participant H as PlaceOrderCommandHandler
  participant R as Repositories
  participant O as Order (domain)
  participant U as UnitOfWork
  C->>V: PlaceOrderCommand
  V->>V: 1–20 items, quantity 1–10, no duplicates (400)
  V->>H: HandleAsync
  H->>R: customer, restaurant (404 if missing)
  H->>R: dishes by ids (one query)
  H->>O: Order.Place(customerId, restaurant, items, dishes, feePolicy, now)
  O->>O: restaurant open? (422) dishes valid? (422) snapshot + pricing
  H->>R: Add(order)
  H->>U: SaveChangesAsync
  H->>H: log OrderPlaced
  H-->>C: OrderDetailsDto
```

### Database

```mermaid
erDiagram
  customers ||--o{ orders : places
  restaurants ||--o{ orders : receives
  orders ||--|{ order_lines : contains
  dishes ||--o{ order_lines : "copied into"
  orders {
    uuid id PK
    uuid customer_id FK "on delete restrict"
    uuid restaurant_id FK "on delete restrict"
    varchar(20) status "not null"
    numeric subtotal "numeric(12,2), not null"
    numeric delivery_fee "numeric(10,2), not null"
    numeric total "numeric(12,2), not null, check total = subtotal + delivery_fee"
    timestamptz placed_at "not null"
    timestamptz status_changed_at "not null"
    varchar(250) cancellation_reason "null (v2)"
    timestamptz cancelled_at "null (v2)"
    xid xmin "system column, concurrency token"
  }
  order_lines {
    uuid order_id PK "FK to orders"
    uuid dish_id PK "FK to dishes, on delete restrict"
    varchar(100) dish_name "not null"
    numeric unit_price "numeric(10,2), not null"
    int quantity "not null, check 1 to 10"
    numeric line_total "numeric(12,2), not null"
  }
```

Indexes: `ix_orders_customer_id_placed_at` on `(customer_id, placed_at DESC)` for history;
`ix_orders_restaurant_id_placed_at` on `(restaurant_id, placed_at DESC)` for a restaurant's orders (v3,
replacing `ix_orders_restaurant_id`); `ix_order_lines_dish_id`. Migrations: `AddOrders` (v1),
`AddOrderCancellationDetails` (v2), `AddOrdersRestaurantPlacedAtIndex` (v3, index only). Check constraint `ck_orders_cancellation_details` (v2):
`(cancellation_reason IS NULL AND cancelled_at IS NULL) OR (status = 'Cancelled' AND cancellation_reason IS NOT NULL AND cancelled_at IS NOT NULL)`.

### Configuration

```json
"DeliveryFee": { "Fee": 40.00, "FreeDeliveryThreshold": 500.00 }
```

### Validation rules

| Request | Rule | Message |
| --- | --- | --- |
| Place | `customerId`, `restaurantId` not empty | "Customer id is required." / "Restaurant id is required." |
| Place | `items` has 1 to 20 entries | "An order must contain between 1 and 20 different dishes." |
| Place | each `dishId` not empty | "Dish id is required." |
| Place | each `quantity` 1 to 10 | "Quantity must be between 1 and 10." |
| Place | no repeated `dishId` | "Each dish can appear only once; increase its quantity instead." |
| Update status | `status` present and a defined value | "Status must be one of: Placed, Preparing, OutForDelivery, Delivered, Cancelled." |
| History | `status` a defined value if given | as above |
| History | paging rules from platform spec | |
| Cancel (v2) | `reason` not empty after trim (a missing body counts as missing) | "Cancellation reason is required." |
| Cancel (v2) | `reason` at most 250 characters after trim | "Cancellation reason must be at most 250 characters." |

### Commands and queries

| Use case | Type | Handler location | Notes |
| --- | --- | --- | --- |
| `PlaceOrderCommand(CustomerId, RestaurantId, Items)` → `OrderDetailsDto` | command | Application/Orders | see sequence diagram; logs `OrderPlaced` |
| `AdvanceOrderStatusCommand(OrderId, Status)` → `OrderStatusDto` | command | Application/Orders | 404; `AdvanceTo`; save; logs `OrderStatusChanged` |
| `CancelOrderCommand(OrderId, Reason)` → `OrderStatusDto` | command | Application/Orders | validator (v2); 404; `Cancel(reason, now)`; save; logs `OrderStatusChanged` without the reason |
| `GetOrderDetailsQuery(OrderId)` → `OrderDetailsDto` | query | Infrastructure/Orders | one SQL statement: orders join restaurants, customers, left join lines |
| `GetCustomerOrdersQuery(CustomerId, Status, Page, PageSize)` → `PagedResult<OrderSummaryDto>` | query | Infrastructure/Orders | 404 if customer missing; newest first, id tie-break; `ToPagedResultAsync` |
| `GetRestaurantOrdersQuery(RestaurantId, Status, SortDirection, Page, PageSize)` → `PagedResult<RestaurantOrderSummaryDto>` (v3) | query | Infrastructure/Orders | 404 if restaurant missing; newest first unless `asc`, id tie-break; joins customers for the name |

### Logging (`Application/Orders/OrderLog.cs`, `[LoggerMessage]`)

| Event | Level | Template |
| --- | --- | --- |
| 4000 OrderPlaced | Information | `Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId} with {LineCount} dishes, total {Total}` |
| 4001 OrderStatusChanged | Information | `Order {OrderId} status changed from {PreviousStatus} to {NewStatus}` |

### Unit tests (`tests/QuickBite.UnitTests/Orders/`)

- `OrderPlaceTests`: happy path snapshots name and price and computes line totals; fee examples ₹320 → 40 /
  360, ₹499.99 → 40 / 539.99, ₹500 → 0 / 500; custom policy values; closed restaurant; each problem reason;
  several problems reported together; item guards (empty, 21 items, quantity 0 and 11, duplicate dish);
  status `Placed` and both timestamps set.
- `OrderLifecycleTests`: each valid forward step; every invalid pair (skip, backwards, same, `Cancelled`
  target) gives `InvalidOrderStatusTransitionException` with the right extensions; final statuses refuse
  everything; `Cancel` only from `Placed`; `StatusChangedAt` updated.
- `DeliveryFeePolicyTests`: below, at and above the threshold; negative values rejected.
- Validator tests for `PlaceOrderCommand`, `AdvanceOrderStatusCommand`, `GetCustomerOrdersQuery` and (v2)
  `CancelOrderCommand`: missing, blank and 251-character reasons fail; 250 characters pass.
- (v2) `OrderLifecycleTests`: `Cancel` stores the trimmed reason and the time; a missing or over-long reason
  is refused and leaves the order `Placed`; orders that are not cancelled have no cancellation details.
- Handler tests: `PlaceOrderCommandHandler` (404 for customer, 404 for restaurant, saves once, logs, maps
  DTO), `AdvanceOrderStatusCommandHandler`, `CancelOrderCommandHandler` (404, success, logs).

### Integration tests (`tests/QuickBite.IntegrationTests/Orders/`)

- `PlaceOrderTests`: `201` + `Location` + body amounts for the three fee examples; every `400` case; unknown
  customer and restaurant `404`; closed restaurant `422`; problem dishes `422` with `problemDishes`; nothing
  saved on failure; delivery fee taken from overridden configuration.
- `GetOrderDetailsTests`: full body; unknown id `404`; exactly one SQL command (command-counting
  interceptor); dish renamed and repriced after ordering leaves the order unchanged.
- `GetCustomerOrdersTests`: newest first; status filter; paging; `dishCount`; unknown customer `404`;
  customer without orders gets an empty page.
- `AdvanceOrderStatusTests`: full walk to `Delivered`; skip, backwards, repeat give `409`; change after
  `Delivered` gives `409`; unknown id `404`; invalid status value `400`; advancing still works after the
  restaurant closes.
- `CancelOrderTests`: cancel while `Placed`; cancel after `Preparing` gives `409` with reason (Figure 4);
  unknown id `404`; cancelled order cannot be advanced; (v2) the reason and time are stored and shown in
  the details; no body, a blank reason and 251 characters give `400`; a missing reason is a `400` even for
  an unknown order; details of an order that is not cancelled show no cancellation values.
- (v2) `Common/MigrationUpgradeTests`: an order cancelled before the upgrade stays `Cancelled` with its
  amounts, and reads with no reason and no cancellation time.
- `OrderConcurrencyTests`: two contexts load the same order, both change it, the second save gives
  `ConcurrencyConflictException`.
- `GetRestaurantOrdersTests` (v3): newest first with customer name and amounts; kitchen queue (`status=placed`,
  `asc`); latest status and change time; only this restaurant's orders; paging; empty list; unknown restaurant
  `404`; `400` per invalid parameter.
