# Plan 02: Cancellation reason

## Reference to Spec

**Spec:** [`docs/specs/004-orders/spec.md`](../../specs/004-orders/spec.md), v2
**Created:** 2026-12-19

## Checklist

- [x] Plan 002-02 complete (this plan adds a case to its `MigrationUpgradeTests`).
- [x] Resolved 2026-12-19: a reason of only spaces counts as missing; the reason is stored trimmed.
- [x] Resolved 2026-12-19: orders cancelled before v2 get no reason and no time; the migration fills nothing
      in (US-16 AC4, spec DR-015).
- [x] Changed during implementation (2026-12-19):
  - One commit instead of two. The domain half alone adds two mapped properties with no columns behind them,
    so the integration tests could not pass between the two commits.
  - The refused-reason domain test is `Cancel_WithoutValidReason_IsRefusedAndOrderUnchanged`: it also
    covers a `Preparing` order, so "stays Placed" no longer described it. Two domain tests were added:
    `Cancel_ReasonOf250Characters_IsAccepted` and `OrdersThatAreNotCancelled_HaveNoCancellationDetails`.
  - `CancelOrderTests.Cancel_WithoutReason_Returns400` also sends `{}`. The Figure 4 test checks that a
    refused cancellation stores nothing, and `Cancel_Twice_Returns409` checks that the first reason is kept.
  - `GetOrderDetailsTests.Get_OrderNotCancelled_HasNoCancellationDetails` reads the raw JSON for a `Placed`
    and a `Delivered` order, so it shows the two fields are present as `null`, not left out.
  - `MigrationUpgradeTests` has a second order case, `Upgrade_Sprint1PlacedOrder_CanBeCancelledWithAReason`,
    which shows the new check constraint accepts a cancellation made after the upgrade.
  - The README says plainly that cancelling is the one place a Sprint 1 client now gets a 400, because
    US-16 makes the reason required.
  - Docker check on the existing volume: row counts and the dish and order checksums matched before and
    after the new image started; the three orders cancelled earlier have no reason and no time; the
    container logs never contain the reason text.
- Layers touched: `Domain/Orders`, `Application/Orders`, `Infrastructure/Orders`, `Persistence/Migrations`,
  `Api/Orders`, the `.http` file, README.
- After this plan: Sprint 2 is complete. Mark specs 002 and 004 v2 `shipped` and tag `sprint-2`.

## Technical Design

### Files changed

```text
src/QuickBite.Domain/Orders/Order.cs                              CancellationReason, CancelledAt, Cancel(reason, cancelledAt)
src/QuickBite.Application/Orders/OrderDtos.cs                     OrderDetailsDto.CancellationReason, CancelledAt
src/QuickBite.Application/Orders/CancelOrder/CancelOrderCommand.cs   Reason; new validator
src/QuickBite.Infrastructure/Orders/OrderConfiguration.cs         reason max 250; ck_orders_cancellation_details
src/QuickBite.Infrastructure/Orders/GetOrderDetailsQueryHandler.cs   projects the two fields
src/QuickBite.Infrastructure/Persistence/Migrations/<timestamp>_AddOrderCancellationDetails.cs
src/QuickBite.Api/Orders/OrderRequests.cs                         CancelOrderRequest
src/QuickBite.Api/Orders/OrdersController.cs                      optional body on POST /cancel
```

### Domain

```csharp
public const int CancellationReasonMaxLength = 250;

public string? CancellationReason { get; private set; }
public DateTimeOffset? CancelledAt { get; private set; }

public void Cancel(string? reason, DateTimeOffset cancelledAt)
{
    // The reason is checked first, matching the request-shape-first order used everywhere else.
    var validReason = Guard.Required(reason, "Reason", CancellationReasonMaxLength);
    if (Status != OrderStatus.Placed) throw new OrderNotCancellableException(Status);

    Status = OrderStatus.Cancelled;
    StatusChangedAt = cancelledAt;
    CancellationReason = validReason;
    CancelledAt = cancelledAt;
}
```

### Application

```csharp
public sealed record CancelOrderCommand(Guid OrderId, string? Reason);

RuleFor(c => c.Reason)
    .Cascade(CascadeMode.Stop)
    .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Cancellation reason is required.")
    .Must(reason => reason!.Trim().Length <= Order.CancellationReasonMaxLength)
    .WithMessage("Cancellation reason must be at most 250 characters.");
```

The handler passes `command.Reason` to `Cancel`. The log entry stays `OrderStatusChanged` without the reason
(spec DR-016). `OrderDetailsDto` gains `CancellationReason` and `CancelledAt` as its last two members.

### Api

```csharp
public sealed record CancelOrderRequest(string? Reason);

[HttpPost("{orderId:guid}/cancel")]
public Task<OrderStatusDto> Cancel(
    Guid orderId,
    [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelOrderRequest? request, ...) =>
    handler.HandleAsync(new CancelOrderCommand(orderId, request?.Reason), cancellationToken);
```

`EmptyBodyBehavior.Allow` lets a request with no body reach the validator, so it gets "Cancellation reason
is required." like any other missing reason (spec DR-012).

### Persistence

- `OrderConfiguration`: `Property(o => o.CancellationReason).HasMaxLength(Order.CancellationReasonMaxLength)`;
  check constraint `ck_orders_cancellation_details` as written in the spec.
- Migration `AddOrderCancellationDetails`: two nullable `AddColumn` calls and one `AddCheckConstraint`. The
  review checks that there is no `UPDATE`: old rows must stay `NULL` (AC4), and the constraint accepts them.

### Callers that must now send a reason

The domain change removes the old `Cancel(cancelledAt)`, and the endpoint rejects a cancellation without a
reason, so these move with it:

- Unit: `OrderLifecycleTests`, `OrderHandlerTests`.
- Integration: `OrderTest.CancelAsync` gets a `reason` parameter with a default, used by `CancelOrderTests`,
  `GetCustomerOrdersTests` and `OrderConcurrencyTests` (which calls `Cancel` directly).
- `.http`: the three US-14 cancel requests get a body, so they still return 200, 409 and 404 and do not turn
  into 400s.

## Tasks

- [x] Domain: `Order` cancellation fields and `Cancel(reason, cancelledAt)`.
- [x] Unit tests: `OrderLifecycleTests` (reason and time stored and trimmed, missing and over-long reasons
      refused before the status check, no details on other orders); update existing cancel tests.
- [x] Application: `CancelOrderCommand` with validator; `OrderDetailsDto` fields.
- [x] Unit tests: `OrderValidatorTests` cancel cases; `OrderHandlerTests` updated.
- [x] Commit: "Require a reason to cancel an order" (merged with the next commit; see the notes above).
- [x] Infrastructure: `OrderConfiguration`, details query projection.
- [x] Migration `AddOrderCancellationDetails`; review the C# and the generated SQL.
- [x] Api: `CancelOrderRequest`, optional body on the cancel endpoint.
- [x] Integration tests: `CancelOrderTests` v2 cases; `GetOrderDetailsTests` (no cancellation values on an
      open order); `MigrationUpgradeTests` order case; callers updated.
- [x] Commit: "Store and show the cancellation reason and time".
- [x] `.http`: reasons on the US-14 requests; US-16 requests: cancel with no body (400), cancel with a blank
      reason (400), cancel with a reason (200), view the cancelled order with its reason and time (200).
- [x] README: 400 example for a missing reason; orders design note.
- [x] Coverage gate at 100%; Docker stack upgraded in place from the Sprint 1 volume and the `.http` file
      replayed.
- [x] Commit; spec 004 changelog row `shipped`; tag `sprint-2`.

## Test Plan

| FR | Test(s) |
| --- | --- |
| 25, 26 | existing `OrderLifecycleTests` and `CancelOrderTests` cases, now sending a reason |
| 31 | `OrderValidatorTests.Cancel_MissingOrBlankReason_Fails`, `Cancel_ReasonOver250Characters_Fails`, `Cancel_ReasonOf250Characters_Passes`; `OrderLifecycleTests.Cancel_WithoutValidReason_IsRefusedAndOrderUnchanged`, `Cancel_ReasonOf250Characters_IsAccepted`; `CancelOrderTests.Cancel_WithoutReason_Returns400` (theory: no body, `{}`, blank, 251 characters), `Cancel_UnknownOrderWithoutReason_Returns400` |
| 32 | `OrderLifecycleTests.Cancel_WhenPlaced_StoresTheTrimmedReasonAndTime`; `CancelOrderTests.Cancel_PlacedOrder_StoresTheReasonAndTime` |
| 33 | `CancelOrderTests.Cancel_PlacedOrder_StoresTheReasonAndTime` (details body); `GetOrderDetailsTests.Get_OrderNotCancelled_HasNoCancellationDetails` (theory: Placed, Delivered); `OrderLifecycleTests.OrdersThatAreNotCancelled_HaveNoCancellationDetails` |
| 34 | `MigrationUpgradeTests.Upgrade_KeepsSprint1CancelledOrders_WithoutReasonOrTime`, `Upgrade_Sprint1PlacedOrder_CanBeCancelledWithAReason` |

Coverage gate stays at 100%.
