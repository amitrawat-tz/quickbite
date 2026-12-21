using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders.AdvanceOrderStatus;

/// <summary>The manager sends the status the order should move to; only the next one in the sequence is accepted.</summary>
public sealed record AdvanceOrderStatusCommand(Guid OrderId, string? Status);

internal sealed class AdvanceOrderStatusCommandValidator : AbstractValidator<AdvanceOrderStatusCommand>
{
    public AdvanceOrderStatusCommandValidator()
    {
        RuleFor(c => c.Status)
            .Must(EnumNames.IsValid<OrderStatus>)
            .WithMessage(EnumNames.OneOfMessage<OrderStatus>("Status"));
    }
}

internal sealed class AdvanceOrderStatusCommandHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<AdvanceOrderStatusCommandHandler> logger) : ICommandHandler<AdvanceOrderStatusCommand, OrderStatusDto>
{
    public async Task<OrderStatusDto> HandleAsync(AdvanceOrderStatusCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.OrderId, cancellationToken)
            ?? throw NotFoundException.For<Order>(command.OrderId);

        var previousStatus = order.Status;
        order.AdvanceTo(EnumNames.Parse<OrderStatus>(command.Status), clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.OrderStatusChanged(order.Id, previousStatus, order.Status);

        return OrderStatusDto.From(order);
    }
}
