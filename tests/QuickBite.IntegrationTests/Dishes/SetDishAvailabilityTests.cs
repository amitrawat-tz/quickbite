using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Dishes;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Dishes;

public class SetDishAvailabilityTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private Task<HttpResponseMessage> SetAsync(Guid restaurantId, Guid dishId, object body) =>
        Client.PutAsJsonAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}/availability", body, Ct);

    [Fact]
    public async Task SetAvailability_BothWays()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id);

        (await ReadAsync<DishDto>(await SetAsync(restaurant.Id, dish.Id, new { isAvailable = false }))).IsAvailable.ShouldBeFalse();
        (await ReadAsync<DishDto>(await SetAsync(restaurant.Id, dish.Id, new { isAvailable = true }))).IsAvailable.ShouldBeTrue();
    }

    [Fact]
    public async Task SetAvailability_SameValueTwice_IsANoOp()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id, available: false);

        var again = await ReadAsync<DishDto>(await SetAsync(restaurant.Id, dish.Id, new { isAvailable = false }));

        again.ShouldBe(dish);
    }

    [Fact]
    public async Task SetAvailability_MissingValue_Returns400()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id);

        var problem = await ReadProblemAsync(await SetAsync(restaurant.Id, dish.Id, new { }), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty("isAvailable")[0].GetString().ShouldBe("isAvailable is required.");
    }

    [Fact]
    public async Task SetAvailability_UnknownDish_Returns404()
    {
        var restaurant = await CreateRestaurantAsync();

        await ReadProblemAsync(await SetAsync(restaurant.Id, Guid.NewGuid(), new { isAvailable = false }), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetAvailability_DishOfOtherRestaurant_Returns404()
    {
        var owner = await CreateRestaurantAsync("Saffron Table");
        var other = await CreateRestaurantAsync("Idli & Co");
        var dish = await CreateDishAsync(owner.Id);

        await ReadProblemAsync(await SetAsync(other.Id, dish.Id, new { isAvailable = false }), HttpStatusCode.NotFound);

        (await ReadAsync<DishDto>(await Client.GetAsync($"/api/restaurants/{owner.Id}/dishes/{dish.Id}", Ct))).IsAvailable.ShouldBeTrue();
    }
}
