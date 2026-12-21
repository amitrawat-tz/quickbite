using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders.CancelOrder;

public sealed record CancelOrderCommand(Guid OrderId, string? Reason);

internal sealed class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(c => c.Reason)
            .Cascade(CascadeMode.Stop)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Cancellation reason is required.")
            .Must(reason => reason!.Trim().Length <= Order.CancellationReasonMaxLength)
            .WithMessage($"Cancellation reason must be at most {Order.CancellationReasonMaxLength} characters.");
    }
}

internal sealed class CancelOrderCommandHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<CancelOrderCommandHandler> logger) : ICommandHandler<CancelOrderCommand, OrderStatusDto>
{
    public async Task<OrderStatusDto> HandleAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.OrderId, cancellationToken)
            ?? throw NotFoundException.For<Order>(command.OrderId);

        var previousStatus = order.Status;
        order.Cancel(command.Reason, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The reason is customer free text and may hold personal details, so it stays out of the logs.
        logger.OrderStatusChanged(order.Id, previousStatus, order.Status);

        return OrderStatusDto.From(order);
    }
}
