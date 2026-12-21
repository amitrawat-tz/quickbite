# Plan 01: Order placement and lifecycle

## Reference to Spec

**Spec:** [`docs/specs/004-orders/spec.md`](../../specs/004-orders/spec.md), v1
**Created:** 2026-12-19

## Checklist

- [x] Plans 001, 002 and 003 complete; plan 000 complete except its first green CI run on GitHub, which
      needs the repository to be pushed.
- [x] Resolved 2026-12-19: an unknown dish id in an order is a problem dish (`422`, reason `NotFound`), not a
      `404` (spec DR-008).
- [x] Resolved 2026-12-19: order history `dishCount` counts different dishes (lines), not the sum of
      quantities (spec DR-011).
- [x] Resolved 2026-12-19: the manager endpoint takes the target status; `Cancelled` through it is a `409`
      (spec DR-006, DR-007).
- [x] Changed during implementation (2026-12-19):
  - Order lines are a mapped entity (`HasMany` with a shadow `OrderId` key and `AutoInclude`), not
    `OwnsMany`. EF Core 10's owned-type builder has no `ComplexProperty`, and `Money` is mapped as a complex
    type everywhere so queries can filter and sort on its amount. The aggregate boundary is unchanged:
    lines are created only by `Order.Place` and always load with their order (spec DR-001 updated).
  - `Order` has no `IsFinal` property: a status with no entry in the transition table is final, so
    `AdvanceTo` needs one lookup and the table stays the only place that knows the sequence (spec updated).
  - The exceptions carry the statuses, not the order id; the id is already in the request URL.
  - One file per use case, as in plans 001 to 003: command, validator and handler together; DTOs in
    `OrderDtos.cs` with `From` methods instead of `OrderMappings.cs`; request records in `OrderRequests.cs`.
  - Status arrives as text and is validated like dish category. The parsing moved from `DishCategories`
    into a shared `EnumNames` helper used by both.
  - `ICustomerRepository.GetByIdAsync` came back (placement needs the customer's name) and `ExistsAsync`,
    which nothing used, was removed (spec 003 updated).
  - `ConcurrencyConflictException` (Application, `409`) is thrown from `SaveChangesAsync` for any
    `DbUpdateConcurrencyException`; `SaveChangesTranslationTests` now expects it.
  - `ConfigureHttpJsonOptions` adds the enum converter for problem details, which do not use the MVC JSON
    options; without it `currentStatus` and `reason` were written as numbers.
  - The "closing a restaurant leaves orders unchanged" check is in
    `GetOrderDetailsTests.LaterMenuAndRestaurantChanges_LeaveThePlacedOrderUnchanged`, together with a dish
    edit and taking the dish off sale, instead of `SetRestaurantStatusTests`.
  - Integration tests share an `OrderTest` base that opens Saffron Table with the three fee-example dishes
    and signs up one customer. `HostTests` gained a startup check: a negative fee stops the host.
  - The two planned commits after the domain ("order commands and queries", "order endpoints and
    migration") became one, because the DI registration test needs the repository and query handlers in
    the same step as the command handlers.
  - The coverage report now leaves out `*.g.cs` files; the `[LoggerMessage]` generated sources are never on
    disk and only produced warnings.
- Layers touched: `Domain/Orders`, `Application/Orders`, `Application/Common`, `Infrastructure/Orders`,
  `Infrastructure/Persistence`, `Api/Orders`, `Program.cs`, `appsettings.json` (`DeliveryFee`).
- After this plan: Sprint 1 is complete. Tag `sprint-1`, then write the Sprint 2 spec versions (002 v2 and
  004 v2) and their plans.

## Technical Design

### Files

```text
src/QuickBite.Domain/Orders/
  Order.cs  OrderLine.cs  OrderItem.cs  OrderStatus.cs  DeliveryFeePolicy.cs
  UnorderableDish.cs  UnorderableReason.cs
  DishesNotOrderableException.cs  InvalidOrderStatusTransitionException.cs  OrderNotCancellableException.cs
  IOrderRepository.cs
src/QuickBite.Application/Common/
  EnumNames.cs  Exceptions/ConcurrencyConflictException.cs
src/QuickBite.Application/Orders/
  OrderDtos.cs  DeliveryFeeOptions.cs  OrderLog.cs
  PlaceOrder/PlaceOrderCommand.cs                 (command, item, validator, handler)
  AdvanceOrderStatus/AdvanceOrderStatusCommand.cs (command, validator, handler)
  CancelOrder/CancelOrderCommand.cs               (command, handler)
  GetOrderDetails/GetOrderDetailsQuery.cs
  GetCustomerOrders/GetCustomerOrdersQuery.cs     (query, validator)
src/QuickBite.Infrastructure/Orders/
  OrderConfiguration.cs (orders and order_lines)  OrderRepository.cs
  GetOrderDetailsQueryHandler.cs  GetCustomerOrdersQueryHandler.cs
src/QuickBite.Api/Orders/
  OrdersController.cs  OrderRequests.cs
```

### State machine in code

```csharp
private static readonly Dictionary<OrderStatus, OrderStatus> NextStatus = new()
{
    [OrderStatus.Placed] = OrderStatus.Preparing,
    [OrderStatus.Preparing] = OrderStatus.OutForDelivery,
    [OrderStatus.OutForDelivery] = OrderStatus.Delivered,
};

public void AdvanceTo(OrderStatus target, DateTimeOffset changedAt)
{
    OrderStatus? next = NextStatus.TryGetValue(Status, out var allowed) ? allowed : null;

    if (next != target)
        throw new InvalidOrderStatusTransitionException(Status, target, next);   // next is null for a final status

    Status = target;
    StatusChangedAt = changedAt;
}

public void Cancel(DateTimeOffset cancelledAt)
{
    if (Status != OrderStatus.Placed) throw new OrderNotCancellableException(Status);
    Status = OrderStatus.Cancelled;
    StatusChangedAt = cancelledAt;
}
```

### Placing an order (handler)

```csharp
var customer = await customers.GetByIdAsync(command.CustomerId, ct) ?? throw NotFoundException.For<Customer>(command.CustomerId);
var restaurant = await restaurants.GetByIdAsync(command.RestaurantId, ct) ?? throw NotFoundException.For<Restaurant>(command.RestaurantId);
var requestedDishes = await dishes.GetByIdsAsync([.. command.Items.Select(i => i.DishId)], ct);

var order = Order.Place(customer.Id, restaurant, [.. command.Items.Select(i => new OrderItem(i.DishId, i.Quantity))],
                        requestedDishes, deliveryFees.Value.ToPolicy(), clock.GetUtcNow());

orders.Add(order);
await unitOfWork.SaveChangesAsync(ct);
logger.OrderPlaced(order.Id, customer.Id, restaurant.Id, order.Lines.Count, order.Total.Amount);
return OrderDetailsDto.From(order, restaurant.Name, customer.FullName);
```

### Persistence

`OrderConfiguration`:

- table `orders`; `Status` as string (max 20); `Subtotal`/`Total` (12,2), `DeliveryFee` (10,2) as complex
  properties; FKs to `customers` and `restaurants` with `Restrict`; index `(CustomerId, PlacedAt)` with
  `IsDescending(false, true)`; check constraint `ck_orders_total` (`total = subtotal + delivery_fee`).
- `Property<uint>("Version").IsRowVersion()`: Npgsql maps it to the `xmin` system column, so the migration
  adds no column (checked in the generated SQL).
- `HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId")` with cascade delete and
  `Navigation(o => o.Lines).AutoInclude()`.

`OrderLineConfiguration`: table `order_lines`, key `(OrderId, DishId)`, FK `DishId` to `dishes` with
`Restrict`, `UnitPrice` (10,2) and `LineTotal` (12,2) as complex properties, check constraint
`ck_order_lines_quantity` (`quantity BETWEEN 1 AND 10`).

`OrderRepository.GetByIdAsync` loads the lines through `AutoInclude`.

Details query: `from o in db.Orders join r in db.Restaurants ... join c in db.Customers ... where o.Id == id
select new OrderDetailsDto(..., o.Lines.OrderBy(l => l.DishName).Select(...).ToList(), ...)` then
`FirstOrDefaultAsync`. EF Core emits one SQL statement with a left join to `order_lines`.

History query: `AnyAsync` on customers (404 check), then orders for the customer, optional status filter,
join restaurants, `orderby PlacedAt descending, Id descending`, project `DishCount = o.Lines.Count`,
`ToPagedResultAsync`.

### Configuration

`DeliveryFeeOptions { decimal Fee = 40m; decimal FreeDeliveryThreshold = 500m; }`, bound from section
`DeliveryFee` in `AddApplication`, validated with `.Validate(o => o.IsValid(), ...).ValidateOnStart()`.
`ToPolicy()` creates `DeliveryFeePolicy(Money.Of(Fee), Money.Of(FreeDeliveryThreshold))`.

## Tasks

- [x] Domain: `OrderStatus`, `OrderItem`, `OrderLine`, `DeliveryFeePolicy`, `UnorderableReason`,
      `UnorderableDish`, the three exceptions, `Order` (`Place`, `AdvanceTo`, `Cancel`), `IOrderRepository`.
- [x] Unit tests: `OrderPlaceTests`, `OrderLifecycleTests`, `DeliveryFeePolicyTests`; exception extensions are
      asserted inside the first two.
- [x] Commit: "Add Order aggregate with pricing and status rules".
- [x] Application: DTOs, `DeliveryFeeOptions`, `OrderLog`, `EnumNames`, `ConcurrencyConflictException`.
- [x] Application: place order; advance status; cancel; details and history queries with the history
      validator.
- [x] Unit tests: `OrderValidatorTests`, `OrderHandlerTests` (with `FakeLogger`), `DeliveryFeeOptionsTests`,
      `EnumNamesTests`, `ConcurrencyConflictExceptionTests`.
- [x] Commit: "Share enum name parsing between dish categories and order statuses".
- [x] Infrastructure: `OrderConfiguration`, `OrderLineConfiguration`, `OrderRepository`, `DbSet<Order> Orders`,
      both query handlers, concurrency translation in `SaveChangesAsync`.
- [x] Migration `AddOrders`: reviewed FKs, composite key, indexes, check constraints and the absent `xmin`
      column in the generated SQL.
- [x] Api: `OrdersController` and request records; `DeliveryFee` section in `appsettings.json`; enum
      converter for problem details.
- [x] Integration tests: `PlaceOrderTests`, `GetOrderDetailsTests`, `GetCustomerOrdersTests`,
      `AdvanceOrderStatusTests`, `CancelOrderTests`, `OrderConcurrencyTests`, `HostTests` startup check.
- [x] Commit: "Add order placement, history and status endpoints".
- [x] `.http`: US-10 to US-14 including every failure case and the Figure 4 journey; replayed twice against
      the Docker stack from an empty database, every status as expected.
- [x] README: design notes for orders, error examples, delivery fee examples and configuration.
- [x] Update spec 004 changelog row to `shipped`; tag `sprint-1`.

## Test Plan

| FR | Test(s) |
| --- | --- |
| 1 | `PlaceOrderTests.Place_Valid_Returns201WithLocationAndTheOrder` |
| 2 | `OrderPlaceTests.Place_NoItems_Throws`, `Place_TwentyOneItems_Throws`, `Place_QuantityOutOfRange_Throws`; `OrderValidatorTests.Place_ItemCountOutOfRange_Fails`, `Place_QuantityOutOfRange_Fails`; `PlaceOrderTests.Place_InvalidRequest_Returns400AndSavesNothing` (theory), `Place_TwentyOneDishes_Returns400` |
| 3 | `OrderPlaceTests.Place_DuplicateDish_Throws`, `OrderValidatorTests.Place_DuplicateDish_Fails`, `PlaceOrderTests.Place_InvalidRequest_Returns400AndSavesNothing` (duplicate case) |
| 4 | `OrderHandlerTests.Place_UnknownCustomer_ThrowsNotFoundAndSavesNothing`, `Place_UnknownRestaurant_ThrowsNotFound`; `PlaceOrderTests.Place_UnknownCustomer_Returns404`, `Place_UnknownRestaurant_Returns404` |
| 5 | `OrderPlaceTests.Place_ClosedRestaurant_Throws`, `Place_ClosedRestaurantIsReportedBeforeDishProblems`; `PlaceOrderTests.Place_ClosedRestaurant_Returns422AndSavesNothing` |
| 6 | `OrderPlaceTests.Place_ProblemDishes_ReportsEveryProblem`, `PlaceOrderTests.Place_ProblemDishes_Returns422ListingEveryOne` |
| 7 | `OrderPlaceTests.Place_SnapshotsNameAndPriceAndComputesLineTotals`, `PlaceOrderTests.Place_Valid_Returns201WithLocationAndTheOrder` |
| 8 | `DeliveryFeePolicyTests`, `OrderPlaceTests.Place_ComputesAmounts`, `Place_UsesTheGivenFeePolicy`; `PlaceOrderTests.Place_AppliesTheDeliveryFeeRule` (320 → 40/360, 499.99 → 40/539.99, 500 → 0/500), `Place_UsesTheConfiguredDeliveryFee`; `DeliveryFeeOptionsTests` |
| 9 | same as 8 |
| 10 | `OrderPlaceTests.Place_SetsPlacedStatusAndTimes` |
| 11 | `OrderHandlerTests.Place_RuleBroken_SavesNothingAndLogsNothing`; the 400 and 422 tests in `PlaceOrderTests` assert no order was stored |
| 12 | `PlaceOrderTests.Place_Valid_Returns201WithLocationAndTheOrder` (`Location` asserted) |
| 13 | `OrderHandlerTests.Place_Valid_SavesOnceLogsAndReturnsDetails` (event 4000 and message) |
| 14 | `GetOrderDetailsTests.Get_ReturnsTheWholeOrderInOneQuery` |
| 15 | `GetOrderDetailsTests.Get_UnknownOrder_Returns404` |
| 16 | `GetOrderDetailsTests.Get_ReturnsTheWholeOrderInOneQuery` (one SQL command) |
| 17 | `GetCustomerOrdersTests.History_ListsOrdersNewestFirstWithoutLines`, `History_OrdersPlacedAtTheSameTime_AreSortedById`, `History_IsPaged` |
| 18 | `GetCustomerOrdersTests.History_FiltersByStatus` |
| 19 | `GetCustomerOrdersTests.History_ListsOrdersNewestFirstWithoutLines`, `History_ShowsOnlyThisCustomersOrders` |
| 20 | `GetCustomerOrdersTests.History_UnknownCustomer_Returns404`, `History_CustomerWithoutOrders_GetsAnEmptyPage` |
| 21 | `OrderLifecycleTests.AdvanceTo_NextStatus_SucceedsAndRecordsTheTime`, `AdvanceOrderStatusTests.Advance_WalksTheOrderToDeliveredOneStepAtATime` |
| 22 | `OrderLifecycleTests.AdvanceTo_AnyOtherTarget_ThrowsNamingTheAllowedNextStatus` (every invalid pair), `AdvanceOrderStatusTests.Advance_AnythingButTheNextStatus_Returns409` |
| 23 | `OrderLifecycleTests.AdvanceTo_FromFinalStatus_Throws`, `AdvanceOrderStatusTests.Advance_DeliveredOrder_Returns409`, `CancelOrderTests.CancelledOrder_CannotBeAdvanced` |
| 24 | `OrderLifecycleTests.AdvanceTo_NextStatus_SucceedsAndRecordsTheTime`, `AdvanceOrderStatusTests.Advance_WalksTheOrderToDeliveredOneStepAtATime` |
| 25 | `OrderLifecycleTests.Cancel_WhenPlaced_Cancels`, `CancelOrderTests.Cancel_PlacedOrder_CancelsIt` |
| 26 | `OrderLifecycleTests.Cancel_NotPlaced_ThrowsWithTheReason`, `CancelOrderTests.Cancel_AfterPreparingStarted_Returns409WithTheReason`, `Cancel_Twice_Returns409` |
| 27 | `OrderHandlerTests.Advance_UnknownOrder_ThrowsNotFound`, `Cancel_UnknownOrder_ThrowsNotFound`; `AdvanceOrderStatusTests.Advance_UnknownOrder_Returns404`, `CancelOrderTests.Cancel_UnknownOrder_Returns404` |
| 28 | `OrderHandlerTests.Advance_Valid_ChangesStatusSavesAndLogs`, `Cancel_Placed_CancelsSavesAndLogs` (event 4001 and message) |
| 29 | `OrderConcurrencyTests.SecondChangeToTheSameOrder_IsRejected`, `SaveChangesTranslationTests.UpdateOfADeletedRow_BecomesConcurrencyConflict` |
| 30 | `GetOrderDetailsTests.LaterMenuAndRestaurantChanges_LeaveThePlacedOrderUnchanged`, `AdvanceOrderStatusTests.Advance_StillWorksAfterTheRestaurantCloses` |

Coverage gate stays at 100% (line and branch).
