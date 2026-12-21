using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

public sealed class OrderNotCancellableException(OrderStatus currentStatus)
    : ConflictException($"Order cannot be cancelled because it is already {currentStatus}. Orders can only be cancelled while {OrderStatus.Placed}.")
{
    public OrderStatus CurrentStatus { get; } = currentStatus;

    public override string Title => "The order cannot be cancelled.";

    public override IReadOnlyDictionary<string, object?> Extensions =>
        new Dictionary<string, object?> { ["currentStatus"] = CurrentStatus };
}
