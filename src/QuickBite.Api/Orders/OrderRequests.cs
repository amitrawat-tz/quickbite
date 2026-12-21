using QuickBite.Application.Common.Paging;
using QuickBite.Application.Orders.PlaceOrder;

namespace QuickBite.Api.Orders;

public sealed record PlaceOrderItemRequest(Guid? DishId, int? Quantity);

public sealed record PlaceOrderRequest(Guid? CustomerId, Guid? RestaurantId, IReadOnlyList<PlaceOrderItemRequest?>? Items)
{
    // Missing values become empty ids and zero so the validator reports them with its usual messages.
    public PlaceOrderCommand ToCommand() => new(
        CustomerId ?? Guid.Empty,
        RestaurantId ?? Guid.Empty,
        [.. (Items ?? []).Select(item => new PlaceOrderItem(item?.DishId ?? Guid.Empty, item?.Quantity ?? 0))]);
}

/// <param name="Status">The status to move to: Preparing, OutForDelivery or Delivered, one step at a time.</param>
public sealed record UpdateOrderStatusRequest(string? Status);

/// <param name="Reason">Why the order is cancelled, at most 250 characters.</param>
public sealed record CancelOrderRequest(string? Reason);

public sealed class CustomerOrdersRequest
{
    /// <summary>Placed, Preparing, OutForDelivery, Delivered or Cancelled.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = PagingDefaults.Page;

    public int PageSize { get; init; } = PagingDefaults.PageSize;
}

public sealed class RestaurantOrdersRequest
{
    /// <summary>Placed, Preparing, OutForDelivery, Delivered or Cancelled.</summary>
    public string? Status { get; init; }

    /// <summary>By time placed: desc (default) for newest first, asc for oldest first.</summary>
    public string? SortDirection { get; init; }

    public int Page { get; init; } = PagingDefaults.Page;

    public int PageSize { get; init; } = PagingDefaults.PageSize;
}
