using QuickBite.Domain.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Restaurants;

public class RestaurantTests
{
    private static readonly DateTimeOffset JoinedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_StartsClosedAndRecordsJoinTime()
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", JoinedAt);

        restaurant.Id.ShouldNotBe(Guid.Empty);
        restaurant.IsOpen.ShouldBeFalse();
        restaurant.JoinedAt.ShouldBe(JoinedAt);
    }

    [Fact]
    public void Create_TrimsNameAndCity()
    {
        var restaurant = Restaurant.Create("  Saffron Table ", " Bengaluru  ", JoinedAt);

        restaurant.Name.ShouldBe("Saffron Table");
        restaurant.City.ShouldBe("Bengaluru");
    }

    [Fact]
    public void Create_GivesEachRestaurantItsOwnId()
    {
        Restaurant.Create("A", "Delhi", JoinedAt).Id.ShouldNotBe(Restaurant.Create("A", "Delhi", JoinedAt).Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_MissingName_Throws(string? name)
    {
        Should.Throw<DomainValidationException>(() => Restaurant.Create(name, "Delhi", JoinedAt)).Field.ShouldBe("Name");
    }

    [Fact]
    public void Create_NameOver100Characters_Throws()
    {
        Should.Throw<DomainValidationException>(() => Restaurant.Create(new string('n', 101), "Delhi", JoinedAt));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Create_MissingCity_Throws(string? city)
    {
        Should.Throw<DomainValidationException>(() => Restaurant.Create("Saffron Table", city, JoinedAt)).Field.ShouldBe("City");
    }

    [Fact]
    public void OpenAndClose_AreIdempotent()
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", JoinedAt);

        restaurant.Open();
        restaurant.Open();
        restaurant.IsOpen.ShouldBeTrue();

        restaurant.Close();
        restaurant.Close();
        restaurant.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void EnsureAcceptingOrders_WhenOpen_DoesNotThrow()
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", JoinedAt);
        restaurant.Open();

        Should.NotThrow(restaurant.EnsureAcceptingOrders);
    }

    [Fact]
    public void EnsureAcceptingOrders_WhenClosed_ThrowsNamingTheRestaurant()
    {
        var restaurant = Restaurant.Create("Saffron Table", "Bengaluru", JoinedAt);

        var ex = Should.Throw<RestaurantClosedException>(restaurant.EnsureAcceptingOrders);

        ex.Message.ShouldBe("Restaurant 'Saffron Table' is closed and is not accepting orders.");
        ex.Title.ShouldBe("The restaurant is closed.");
        ex.RestaurantId.ShouldBe(restaurant.Id);
        ex.Extensions["restaurantId"].ShouldBe(restaurant.Id);
    }
}
