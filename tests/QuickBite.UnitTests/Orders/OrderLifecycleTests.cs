using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Orders;

public class OrderLifecycleTests
{
    private static readonly DateTimeOffset PlacedAt = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static readonly OrderStatus[] Journey =
        [OrderStatus.Placed, OrderStatus.Preparing, OrderStatus.OutForDelivery, OrderStatus.Delivered];

    /// <summary>An order walked forward to the given status (or cancelled).</summary>
    private static Order OrderIn(OrderStatus status)
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", PlacedAt);
        restaurant.Open();
        var dish = Dish.Create(restaurant.Id, "Paneer Tikka", null, 160m, DishCategory.Starter, isVegetarian: true);
        var order = Order.Place(Guid.CreateVersion7(), restaurant, [new OrderItem(dish.Id, 1)], [dish],
            new DeliveryFeePolicy(Money.Of(40m), Money.Of(500m)), PlacedAt);

        if (status == OrderStatus.Cancelled)
        {
            order.Cancel("Ordered by mistake", PlacedAt);
            return order;
        }

        foreach (var next in Journey.Skip(1).TakeWhile(s => s <= status))
        {
            order.AdvanceTo(next, PlacedAt);
        }

        return order;
    }

    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Preparing, OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Delivered)]
    public void AdvanceTo_NextStatus_SucceedsAndRecordsTheTime(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);
        var changedAt = PlacedAt.AddMinutes(15);

        order.AdvanceTo(to, changedAt);

        order.Status.ShouldBe(to);
        order.StatusChangedAt.ShouldBe(changedAt);
        order.PlacedAt.ShouldBe(PlacedAt);
    }

    public static TheoryData<OrderStatus, OrderStatus, OrderStatus> InvalidMoves()
    {
        var data = new TheoryData<OrderStatus, OrderStatus, OrderStatus>();
        foreach (var from in new[] { OrderStatus.Placed, OrderStatus.Preparing, OrderStatus.OutForDelivery })
        {
            var next = Journey[Array.IndexOf(Journey, from) + 1];
            foreach (var target in Enum.GetValues<OrderStatus>().Where(t => t != next))
            {
                data.Add(from, target, next);
            }
        }

        return data;
    }

    // Skipping ahead, going back, repeating the current status and Cancelled are all refused.
    [Theory]
    [MemberData(nameof(InvalidMoves))]
    public void AdvanceTo_AnyOtherTarget_ThrowsNamingTheAllowedNextStatus(OrderStatus from, OrderStatus target, OrderStatus allowed)
    {
        var order = OrderIn(from);

        var ex = Should.Throw<InvalidOrderStatusTransitionException>(() => order.AdvanceTo(target, PlacedAt.AddHours(1)));

        ex.Message.ShouldBe($"Order cannot move from {from} to {target}. The next status is {allowed}.");
        ex.Title.ShouldBe("Invalid order status change.");
        ex.Extensions["currentStatus"].ShouldBe(from);
        ex.Extensions["allowedNextStatus"].ShouldBe(allowed);
        order.Status.ShouldBe(from);
        order.StatusChangedAt.ShouldBe(PlacedAt);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void AdvanceTo_FromFinalStatus_Throws(OrderStatus final)
    {
        var order = OrderIn(final);

        foreach (var target in Enum.GetValues<OrderStatus>())
        {
            var ex = Should.Throw<InvalidOrderStatusTransitionException>(() => order.AdvanceTo(target, PlacedAt));

            ex.Message.ShouldBe($"Order cannot move from {final} to {target} because {final} is a final status.");
            ex.CurrentStatus.ShouldBe(final);
            ex.AllowedNextStatus.ShouldBeNull();
            ex.Extensions["allowedNextStatus"].ShouldBeNull();
        }
    }

    [Fact]
    public void Cancel_WhenPlaced_StoresTheTrimmedReasonAndTime()
    {
        var order = OrderIn(OrderStatus.Placed);
        var cancelledAt = PlacedAt.AddMinutes(2);

        order.Cancel("  Ordered from the wrong address  ", cancelledAt);

        order.Status.ShouldBe(OrderStatus.Cancelled);
        order.StatusChangedAt.ShouldBe(cancelledAt);
        order.CancellationReason.ShouldBe("Ordered from the wrong address");
        order.CancelledAt.ShouldBe(cancelledAt);
    }

    [Fact]
    public void Cancel_ReasonOf250Characters_IsAccepted()
    {
        var order = OrderIn(OrderStatus.Placed);

        order.Cancel(new string('r', 250), PlacedAt);

        order.CancellationReason!.Length.ShouldBe(250);
    }

    // The reason is checked before the status, so even an order that could not be cancelled reports it.
    [Theory]
    [InlineData(OrderStatus.Placed, null, "Reason is required.")]
    [InlineData(OrderStatus.Placed, "   ", "Reason is required.")]
    [InlineData(OrderStatus.Placed, "251", "Reason must be at most 250 characters.")]
    [InlineData(OrderStatus.Preparing, "", "Reason is required.")]
    public void Cancel_WithoutValidReason_IsRefusedAndOrderUnchanged(OrderStatus status, string? reason, string message)
    {
        var order = OrderIn(status);
        var sent = reason == "251" ? new string('r', 251) : reason;

        var ex = Should.Throw<DomainValidationException>(() => order.Cancel(sent, PlacedAt.AddMinutes(5)));

        (ex.Field, ex.Message).ShouldBe(("Reason", message));
        order.Status.ShouldBe(status);
        order.CancellationReason.ShouldBeNull();
        order.CancelledAt.ShouldBeNull();
    }

    [Theory]
    [InlineData(OrderStatus.Placed)]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.Delivered)]
    public void OrdersThatAreNotCancelled_HaveNoCancellationDetails(OrderStatus status)
    {
        var order = OrderIn(status);

        order.CancellationReason.ShouldBeNull();
        order.CancelledAt.ShouldBeNull();
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Cancel_NotPlaced_ThrowsWithTheReason(OrderStatus status)
    {
        var order = OrderIn(status);

        var ex = Should.Throw<OrderNotCancellableException>(() => order.Cancel("Changed my mind", PlacedAt.AddHours(1)));

        ex.Message.ShouldBe($"Order cannot be cancelled because it is already {status}. Orders can only be cancelled while Placed.");
        ex.Title.ShouldBe("The order cannot be cancelled.");
        ex.CurrentStatus.ShouldBe(status);
        ex.Extensions["currentStatus"].ShouldBe(status);
        order.Status.ShouldBe(status);
    }
}
