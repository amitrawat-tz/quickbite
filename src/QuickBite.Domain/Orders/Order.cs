using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Domain.Orders;

public sealed class Order : Entity
{
    public const int MinLines = 1;
    public const int MaxLines = 20;
    public const int MinQuantity = 1;
    public const int MaxQuantity = 10;
    public const int CancellationReasonMaxLength = 250;

    public static readonly string LineCountMessage = $"An order must contain between {MinLines} and {MaxLines} different dishes.";
    public const string DuplicateDishMessage = "Each dish can appear only once; increase its quantity instead.";

    // The only forward moves. Delivered and Cancelled have no entry: they are final.
    private static readonly Dictionary<OrderStatus, OrderStatus> NextStatus = new()
    {
        [OrderStatus.Placed] = OrderStatus.Preparing,
        [OrderStatus.Preparing] = OrderStatus.OutForDelivery,
        [OrderStatus.OutForDelivery] = OrderStatus.Delivered,
    };

    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    public Guid CustomerId { get; private set; }

    public Guid RestaurantId { get; private set; }

    public OrderStatus Status { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    public Money Subtotal { get; private set; } = null!;

    public Money DeliveryFee { get; private set; } = null!;

    public Money Total { get; private set; } = null!;

    public DateTimeOffset PlacedAt { get; private set; }

    public DateTimeOffset StatusChangedAt { get; private set; }

    /// <summary>Set only by <see cref="Cancel"/>. Orders cancelled before reasons were recorded have none.</summary>
    public string? CancellationReason { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>
    /// Runs every placement check and prices the order. An order that comes back from here is valid;
    /// anything wrong throws before an order exists.
    /// </summary>
    public static Order Place(
        Guid customerId,
        Restaurant restaurant,
        IReadOnlyCollection<OrderItem> items,
        IReadOnlyCollection<Dish> dishes,
        DeliveryFeePolicy deliveryFeePolicy,
        DateTimeOffset placedAt)
    {
        EnsureValidItems(items);
        restaurant.EnsureAcceptingOrders();

        var dishesById = dishes.ToDictionary(d => d.Id);
        var problems = items
            .Select(item => FindProblem(item.DishId, dishesById, restaurant))
            .OfType<UnorderableDish>()
            .ToList();

        if (problems.Count > 0)
        {
            throw new DishesNotOrderableException(restaurant.Name, problems);
        }

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            RestaurantId = restaurant.Id,
            Status = OrderStatus.Placed,
            PlacedAt = placedAt,
            StatusChangedAt = placedAt,
        };

        order._lines.AddRange(items.Select(item => OrderLine.From(dishesById[item.DishId], item.Quantity)));
        order.Subtotal = order._lines.Aggregate(Money.Zero, (sum, line) => sum + line.LineTotal);
        order.DeliveryFee = deliveryFeePolicy.FeeFor(order.Subtotal);
        order.Total = order.Subtotal + order.DeliveryFee;

        return order;
    }

    /// <summary>Moves to the next status. Skipping, going back, repeating or leaving a final status is refused.</summary>
    public void AdvanceTo(OrderStatus target, DateTimeOffset changedAt)
    {
        OrderStatus? next = NextStatus.TryGetValue(Status, out var allowed) ? allowed : null;

        if (next != target)
        {
            throw new InvalidOrderStatusTransitionException(Status, target, next);
        }

        Status = target;
        StatusChangedAt = changedAt;
    }

    public void Cancel(string? reason, DateTimeOffset cancelledAt)
    {
        // The reason is checked first: a malformed request is reported before the order's state.
        var validReason = Guard.Required(reason, "Reason", CancellationReasonMaxLength);

        if (Status != OrderStatus.Placed)
        {
            throw new OrderNotCancellableException(Status);
        }

        Status = OrderStatus.Cancelled;
        StatusChangedAt = cancelledAt;
        CancellationReason = validReason;
        CancelledAt = cancelledAt;
    }

    private static void EnsureValidItems(IReadOnlyCollection<OrderItem> items)
    {
        if (items.Count is < MinLines or > MaxLines)
        {
            throw new DomainValidationException("Items", LineCountMessage);
        }

        foreach (var item in items)
        {
            Guard.InRange(item.Quantity, MinQuantity, MaxQuantity, nameof(OrderItem.Quantity));
        }

        if (items.DistinctBy(i => i.DishId).Count() != items.Count)
        {
            throw new DomainValidationException("Items", DuplicateDishMessage);
        }
    }

    private static UnorderableDish? FindProblem(Guid dishId, Dictionary<Guid, Dish> dishesById, Restaurant restaurant)
    {
        if (!dishesById.TryGetValue(dishId, out var dish))
        {
            return new UnorderableDish(dishId, null, UnorderableReason.NotFound);
        }

        if (!dish.BelongsTo(restaurant.Id))
        {
            return new UnorderableDish(dishId, dish.Name, UnorderableReason.DifferentRestaurant);
        }

        return dish.IsAvailable ? null : new UnorderableDish(dishId, dish.Name, UnorderableReason.Unavailable);
    }
}
