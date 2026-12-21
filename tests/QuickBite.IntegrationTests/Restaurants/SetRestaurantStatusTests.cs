using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Restaurants;

public class SetRestaurantStatusTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private Task<HttpResponseMessage> SetStatusAsync(Guid id, object body) =>
        Client.PutAsJsonAsync($"/api/restaurants/{id}/status", body, Ct);

    [Fact]
    public async Task SetStatus_OpenThenClose_ChangesStatus()
    {
        var restaurant = await CreateRestaurantAsync();

        (await ReadAsync<RestaurantDto>(await SetStatusAsync(restaurant.Id, new { isOpen = true }))).IsOpen.ShouldBeTrue();
        (await ReadAsync<RestaurantDto>(await SetStatusAsync(restaurant.Id, new { isOpen = false }))).IsOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task SetStatus_SameStatusTwice_IsANoOp()
    {
        var restaurant = await CreateRestaurantAsync(open: true);

        var again = await ReadAsync<RestaurantDto>(await SetStatusAsync(restaurant.Id, new { isOpen = true }));

        again.ShouldBe(restaurant);
    }

    [Fact]
    public async Task SetStatus_MissingIsOpen_Returns400()
    {
        var restaurant = await CreateRestaurantAsync();

        var problem = await ReadProblemAsync(await SetStatusAsync(restaurant.Id, new { }), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty("isOpen")[0].GetString().ShouldBe("isOpen is required.");
    }

    [Fact]
    public async Task SetStatus_UnknownRestaurant_Returns404()
    {
        var id = Guid.NewGuid();

        var problem = await ReadProblemAsync(await SetStatusAsync(id, new { isOpen = true }), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Restaurant '{id}' was not found.");
    }
}
