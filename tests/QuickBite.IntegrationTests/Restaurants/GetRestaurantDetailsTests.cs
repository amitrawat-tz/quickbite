using System.Net;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Restaurants;

public class GetRestaurantDetailsTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetById_CountsOnlyAvailableDishes()
    {
        var restaurant = await CreateRestaurantAsync(open: true);
        await CreateDishAsync(restaurant.Id, "Paneer Tikka");
        await CreateDishAsync(restaurant.Id, "Veg Biryani");
        await CreateDishAsync(restaurant.Id, "Rogan Josh", available: false);
        var other = await CreateRestaurantAsync("Idli & Co");
        await CreateDishAsync(other.Id, "Masala Dosa");
        Fixture.Factory.SqlCommands.Reset();

        var details = await ReadAsync<RestaurantDetailsDto>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}", Ct));

        details.ShouldBe(new RestaurantDetailsDto(restaurant.Id, "Saffron Table", "Bengaluru", true, restaurant.JoinedAt, 2));
        Fixture.Factory.SqlCommands.Count.ShouldBe(1);
    }

    [Fact]
    public async Task GetById_NoDishes_CountsZero()
    {
        var restaurant = await CreateRestaurantAsync();

        var details = await ReadAsync<RestaurantDetailsDto>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}", Ct));

        details.AvailableDishCount.ShouldBe(0);
        details.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task GetById_Unknown_Returns404()
    {
        var id = Guid.NewGuid();

        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/restaurants/{id}", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Restaurant '{id}' was not found.");
    }
}
