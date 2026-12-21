using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

public sealed record OrderLineDto(Guid DishId, string DishName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderDetailsDto(
    Guid Id,
    OrderStatus Status,
    Guid RestaurantId,
    string RestaurantName,
    Guid CustomerId,
    string CustomerName,
    DateTimeOffset PlacedAt,
    DateTimeOffset StatusChangedAt,
    IReadOnlyList<OrderLineDto> Lines,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    string? CancellationReason,
    DateTimeOffset? CancelledAt)
{
    /// <summary>Lines are sorted by dish name, the same order the details query uses.</summary>
    public static OrderDetailsDto From(Order order, string restaurantName, string customerName) => new(
        order.Id,
        order.Status,
        order.RestaurantId,
        restaurantName,
        order.CustomerId,
        customerName,
        order.PlacedAt,
        order.StatusChangedAt,
        order.Lines
            .OrderBy(l => l.DishName, StringComparer.Ordinal)
            .Select(l => new OrderLineDto(l.DishId, l.DishName, l.UnitPrice.Amount, l.Quantity, l.LineTotal.Amount))
            .ToList(),
        order.Subtotal.Amount,
        order.DeliveryFee.Amount,
        order.Total.Amount,
        order.CancellationReason,
        order.CancelledAt);
}

/// <summary>One row of a customer's order history: no lines, just how many different dishes.</summary>
public sealed record OrderSummaryDto(
    Guid Id,
    Guid RestaurantId,
    string RestaurantName,
    int DishCount,
    decimal Total,
    OrderStatus Status,
    DateTimeOffset PlacedAt);

/// <summary>One row of a restaurant's incoming orders: who ordered, how much, and where it stands.</summary>
public sealed record RestaurantOrderSummaryDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    int DishCount,
    decimal Total,
    OrderStatus Status,
    DateTimeOffset PlacedAt,
    DateTimeOffset StatusChangedAt);

public sealed record OrderStatusDto(Guid Id, OrderStatus Status, DateTimeOffset StatusChangedAt)
{
    public static OrderStatusDto From(Order order) => new(order.Id, order.Status, order.StatusChangedAt);
}
