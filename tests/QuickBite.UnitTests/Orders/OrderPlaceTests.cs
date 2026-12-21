using System.Globalization;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Orders;

public class OrderPlaceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    private static readonly DeliveryFeePolicy DefaultFees = new(Money.Of(40m), Money.Of(500m));
    private static readonly Guid CustomerId = Guid.CreateVersion7();

    private readonly Restaurant _restaurant = OpenRestaurant("Saffron Table");
    private readonly Dish _paneerTikka;
    private readonly Dish _vegBiryani;
    private readonly Dish _butterChicken;

    public OrderPlaceTests()
    {
        _paneerTikka = Dish.Create(_restaurant.Id, "Paneer Tikka", null, 160.00m, DishCategory.Starter, isVegetarian: true);
        _vegBiryani = Dish.Create(_restaurant.Id, "Veg Biryani", null, 249.99m, DishCategory.MainCourse, isVegetarian: true);
        _butterChicken = Dish.Create(_restaurant.Id, "Butter Chicken", null, 250.00m, DishCategory.MainCourse, isVegetarian: false);
    }

    private static Restaurant OpenRestaurant(string name)
    {
        var restaurant = Restaurant.Create(name, "Bengaluru", Now);
        restaurant.Open();
        return restaurant;
    }

    private Order Place(params OrderItem[] items) =>
        Order.Place(CustomerId, _restaurant, items, [_paneerTikka, _vegBiryani, _butterChicken], DefaultFees, Now);

    [Fact]
    public void Place_SetsPlacedStatusAndTimes()
    {
        var order = Place(new OrderItem(_paneerTikka.Id, 1));

        order.Id.ShouldNotBe(Guid.Empty);
        order.CustomerId.ShouldBe(CustomerId);
        order.RestaurantId.ShouldBe(_restaurant.Id);
        order.Status.ShouldBe(OrderStatus.Placed);
        order.PlacedAt.ShouldBe(Now);
        order.StatusChangedAt.ShouldBe(Now);
    }

    [Fact]
    public void Place_SnapshotsNameAndPriceAndComputesLineTotals()
    {
        var order = Place(new OrderItem(_paneerTikka.Id, 2), new OrderItem(_vegBiryani.Id, 1));

        order.Lines.Count.ShouldBe(2);
        var tikka = order.Lines.Single(l => l.DishId == _paneerTikka.Id);
        tikka.DishName.ShouldBe("Paneer Tikka");
        tikka.UnitPrice.ShouldBe(Money.Of(160m));
        tikka.Quantity.ShouldBe(2);
        tikka.LineTotal.ShouldBe(Money.Of(320m));

        _paneerTikka.UpdateDetails("Paneer Tikka Platter", null, 199m, DishCategory.Starter, isVegetarian: true);
        tikka.DishName.ShouldBe("Paneer Tikka");
        tikka.UnitPrice.ShouldBe(Money.Of(160m));
    }

    // The brief's three delivery fee examples, built from Saffron Table's sample prices.
    [Theory]
    [InlineData("paneer:2", "320.00", "40.00", "360.00")]
    [InlineData("biryani:1,butter:1", "499.99", "40.00", "539.99")]
    [InlineData("butter:2", "500.00", "0.00", "500.00")]
    public void Place_ComputesAmounts(string basket, string subtotal, string fee, string total)
    {
        var dishes = new Dictionary<string, Guid>
        {
            ["paneer"] = _paneerTikka.Id,
            ["biryani"] = _vegBiryani.Id,
            ["butter"] = _butterChicken.Id,
        };
        var items = basket.Split(',')
            .Select(entry => entry.Split(':'))
            .Select(parts => new OrderItem(dishes[parts[0]], int.Parse(parts[1], CultureInfo.InvariantCulture)))
            .ToArray();

        var order = Place(items);

        order.Subtotal.ToString().ShouldBe(subtotal);
        order.DeliveryFee.ToString().ShouldBe(fee);
        order.Total.ToString().ShouldBe(total);
    }

    [Fact]
    public void Place_UsesTheGivenFeePolicy()
    {
        var policy = new DeliveryFeePolicy(Money.Of(25m), Money.Of(300m));

        var cheap = Order.Place(CustomerId, _restaurant, [new OrderItem(_vegBiryani.Id, 1)], [_vegBiryani], policy, Now);
        var large = Order.Place(CustomerId, _restaurant, [new OrderItem(_paneerTikka.Id, 2)], [_paneerTikka], policy, Now);

        cheap.DeliveryFee.ShouldBe(Money.Of(25m));
        large.DeliveryFee.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Place_ClosedRestaurant_Throws()
    {
        _restaurant.Close();

        var ex = Should.Throw<RestaurantClosedException>(() => Place(new OrderItem(_paneerTikka.Id, 1)));

        ex.Message.ShouldBe("Restaurant 'Saffron Table' is closed and is not accepting orders.");
    }

    [Fact]
    public void Place_ProblemDishes_ReportsEveryProblem()
    {
        var other = OpenRestaurant("Idli & Co");
        var dosa = Dish.Create(other.Id, "Masala Dosa", null, 120m, DishCategory.MainCourse, isVegetarian: true);
        _butterChicken.MarkUnavailable();
        var missingId = Guid.CreateVersion7();

        var ex = Should.Throw<DishesNotOrderableException>(() => Order.Place(
            CustomerId,
            _restaurant,
            [new OrderItem(_paneerTikka.Id, 1), new OrderItem(missingId, 1), new OrderItem(dosa.Id, 1), new OrderItem(_butterChicken.Id, 2)],
            [_paneerTikka, dosa, _butterChicken],
            DefaultFees,
            Now));

        ex.ProblemDishes.ShouldBe(
        [
            new UnorderableDish(missingId, null, UnorderableReason.NotFound),
            new UnorderableDish(dosa.Id, "Masala Dosa", UnorderableReason.DifferentRestaurant),
            new UnorderableDish(_butterChicken.Id, "Butter Chicken", UnorderableReason.Unavailable),
        ]);
        ex.Message.ShouldBe("3 of the requested dishes cannot be ordered from Saffron Table.");
        ex.Title.ShouldBe("Some dishes cannot be ordered.");
        ex.Extensions["problemDishes"].ShouldBeSameAs(ex.ProblemDishes);
    }

    [Fact]
    public void Place_ClosedRestaurantIsReportedBeforeDishProblems()
    {
        _restaurant.Close();

        Should.Throw<RestaurantClosedException>(() => Place(new OrderItem(Guid.CreateVersion7(), 1)));
    }

    [Fact]
    public void Place_NoItems_Throws()
    {
        var ex = Should.Throw<DomainValidationException>(() => Place());

        ex.Message.ShouldBe("An order must contain between 1 and 20 different dishes.");
    }

    [Fact]
    public void Place_TwentyOneItems_Throws()
    {
        var items = Enumerable.Range(0, 21).Select(_ => new OrderItem(Guid.CreateVersion7(), 1)).ToArray();

        Should.Throw<DomainValidationException>(() => Place(items)).Field.ShouldBe("Items");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Place_QuantityOutOfRange_Throws(int quantity)
    {
        var ex = Should.Throw<DomainValidationException>(() => Place(new OrderItem(_paneerTikka.Id, quantity)));

        ex.Message.ShouldBe("Quantity must be between 1 and 10.");
    }

    [Fact]
    public void Place_DuplicateDish_Throws()
    {
        var ex = Should.Throw<DomainValidationException>(
            () => Place(new OrderItem(_paneerTikka.Id, 1), new OrderItem(_paneerTikka.Id, 2)));

        ex.Message.ShouldBe("Each dish can appear only once; increase its quantity instead.");
    }

    [Fact]
    public void Place_BoundaryItemCountAndQuantities_AreAccepted()
    {
        var dishes = Enumerable.Range(1, 20)
            .Select(i => Dish.Create(_restaurant.Id, $"Dish {i}", null, 10m, DishCategory.Starter, isVegetarian: false))
            .ToList();
        var items = dishes.Select((d, i) => new OrderItem(d.Id, i % 2 == 0 ? 1 : 10)).ToArray();

        var order = Order.Place(CustomerId, _restaurant, items, dishes, DefaultFees, Now);

        order.Lines.Count.ShouldBe(20);
        order.Subtotal.ShouldBe(Money.Of(1100m));
    }
}
