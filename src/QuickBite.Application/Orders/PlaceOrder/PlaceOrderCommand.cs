using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Persistence;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Orders.PlaceOrder;

public sealed record PlaceOrderItem(Guid DishId, int Quantity);

public sealed record PlaceOrderCommand(Guid CustomerId, Guid RestaurantId, IReadOnlyList<PlaceOrderItem> Items);

/// <summary>
/// Everything that can be told from the request alone (400). Rules that need stored data, such as a
/// closed restaurant or an unavailable dish, are checked by Order.Place (422).
/// </summary>
internal sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty().WithMessage("Customer id is required.");
        RuleFor(c => c.RestaurantId).NotEmpty().WithMessage("Restaurant id is required.");

        RuleFor(c => c.Items)
            .Must(items => items.Count is >= Order.MinLines and <= Order.MaxLines).WithMessage(Order.LineCountMessage)
            .Must(items => items.DistinctBy(i => i.DishId).Count() == items.Count).WithMessage(Order.DuplicateDishMessage);

        RuleForEach(c => c.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.DishId).NotEmpty().WithMessage("Dish id is required.");
            item.RuleFor(i => i.Quantity)
                .InclusiveBetween(Order.MinQuantity, Order.MaxQuantity)
                .WithMessage($"Quantity must be between {Order.MinQuantity} and {Order.MaxQuantity}.");
        });
    }
}

internal sealed class PlaceOrderCommandHandler(
    ICustomerRepository customers,
    IRestaurantRepository restaurants,
    IDishRepository dishes,
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    IOptions<DeliveryFeeOptions> deliveryFees,
    TimeProvider clock,
    ILogger<PlaceOrderCommandHandler> logger) : ICommandHandler<PlaceOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        var customer = await customers.GetByIdAsync(command.CustomerId, cancellationToken)
            ?? throw NotFoundException.For<Customer>(command.CustomerId);
        var restaurant = await restaurants.GetByIdAsync(command.RestaurantId, cancellationToken)
            ?? throw NotFoundException.For<Restaurant>(command.RestaurantId);
        var requestedDishes = await dishes.GetByIdsAsync([.. command.Items.Select(i => i.DishId)], cancellationToken);

        var order = Order.Place(
            customer.Id,
            restaurant,
            [.. command.Items.Select(i => new OrderItem(i.DishId, i.Quantity))],
            requestedDishes,
            deliveryFees.Value.ToPolicy(),
            clock.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.OrderPlaced(order.Id, customer.Id, restaurant.Id, order.Lines.Count, order.Total.Amount);

        return OrderDetailsDto.From(order, restaurant.Name, customer.FullName);
    }
}
