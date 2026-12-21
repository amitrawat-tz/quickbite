using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

public sealed class InvalidOrderStatusTransitionException(OrderStatus currentStatus, OrderStatus requestedStatus, OrderStatus? allowedNextStatus)
    : ConflictException(allowedNextStatus is { } next
        ? $"Order cannot move from {currentStatus} to {requestedStatus}. The next status is {next}."
        : $"Order cannot move from {currentStatus} to {requestedStatus} because {currentStatus} is a final status.")
{
    public OrderStatus CurrentStatus { get; } = currentStatus;

    public OrderStatus? AllowedNextStatus { get; } = allowedNextStatus;

    public override string Title => "Invalid order status change.";

    public override IReadOnlyDictionary<string, object?> Extensions => new Dictionary<string, object?>
    {
        ["currentStatus"] = CurrentStatus,
        ["allowedNextStatus"] = AllowedNextStatus,
    };
}
