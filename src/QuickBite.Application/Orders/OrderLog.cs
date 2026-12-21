using Microsoft.Extensions.Logging;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>
/// Structured log messages for orders. The source generator turns each template into a cached, allocation-free
/// logger call, and every placeholder becomes a searchable field in the JSON logs.
/// </summary>
internal static partial class OrderLog
{
    [LoggerMessage(
        EventId = 4000,
        Level = LogLevel.Information,
        Message = "Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId} with {LineCount} dishes, total {Total}")]
    public static partial void OrderPlaced(this ILogger logger, Guid orderId, Guid customerId, Guid restaurantId, int lineCount, decimal total);

    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Information,
        Message = "Order {OrderId} status changed from {PreviousStatus} to {NewStatus}")]
    public static partial void OrderStatusChanged(this ILogger logger, Guid orderId, OrderStatus previousStatus, OrderStatus newStatus);
}
