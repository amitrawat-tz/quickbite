using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Dishes;
using QuickBite.Domain.Dishes;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Dishes;

public class UpdateDishTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private Task<HttpResponseMessage> UpdateAsync(Guid restaurantId, Guid dishId, object body) =>
        Client.PutAsJsonAsync($"/api/restaurants/{restaurantId}/dishes/{dishId}", body, Ct);

    [Fact]
    public async Task Update_ValidBody_ReplacesAllValues()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id);

        var updated = await ReadAsync<DishDto>(await UpdateAsync(restaurant.Id, dish.Id, new
        {
            name = "Paneer Tikka Platter",
            description = "Serves two",
            price = 299.5m,
            category = "MainCourse",
        }));

        updated.ShouldBe(new DishDto(dish.Id, restaurant.Id, "Paneer Tikka Platter", "Serves two", 299.50m, DishCategory.MainCourse, true, false));
        (await ReadAsync<DishDto>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}", Ct))).ShouldBe(updated);
    }

    // An older client edits the price without knowing about the flag; the flag must survive.
    [Fact]
    public async Task Update_WithoutVegetarianFlag_KeepsIt()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id, vegetarian: true);

        var updated = await ReadAsync<DishDto>(
            await UpdateAsync(restaurant.Id, dish.Id, new { name = "Paneer Tikka", price = 175m, category = "Starter" }));

        (updated.Price, updated.IsVegetarian).ShouldBe((175m, true));
    }

    [Fact]
    public async Task Update_WithFalse_ClearsIt()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id, vegetarian: true);

        var updated = await ReadAsync<DishDto>(
            await UpdateAsync(restaurant.Id, dish.Id, new { name = "Paneer Tikka", price = 160m, category = "Starter", isVegetarian = false }));

        updated.IsVegetarian.ShouldBeFalse();
        (await ReadAsync<DishDto>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}", Ct))).IsVegetarian.ShouldBeFalse();
    }

    [Fact]
    public async Task Update_WithoutDescription_ClearsIt()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await ReadAsync<DishDto>(
            await Client.PostAsJsonAsync(
                $"/api/restaurants/{restaurant.Id}/dishes",
                new { name = "Dal", description = "Slow cooked", price = 200m, category = "MainCourse" },
                Ct),
            HttpStatusCode.Created);

        var updated = await ReadAsync<DishDto>(
            await UpdateAsync(restaurant.Id, dish.Id, new { name = "Dal", price = 200m, category = "MainCourse" }));

        updated.Description.ShouldBeNull();
    }

    [Fact]
    public async Task Update_KeepsAvailability()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id, available: false);

        var updated = await ReadAsync<DishDto>(
            await UpdateAsync(restaurant.Id, dish.Id, new { name = "Dal", price = 200m, category = "MainCourse" }));

        updated.IsAvailable.ShouldBeFalse();
    }

    [Fact]
    public async Task Update_InvalidBody_Returns400AndChangesNothing()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id);

        var problem = await ReadProblemAsync(
            await UpdateAsync(restaurant.Id, dish.Id, new { name = "", price = 20000m, category = "Soup" }),
            HttpStatusCode.BadRequest);

        var errors = problem.GetProperty("errors");
        errors.TryGetProperty("name", out _).ShouldBeTrue();
        errors.TryGetProperty("price", out _).ShouldBeTrue();
        errors.TryGetProperty("category", out _).ShouldBeTrue();
        (await ReadAsync<DishDto>(await Client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}", Ct))).ShouldBe(dish);
    }

    [Fact]
    public async Task Update_UnknownDish_Returns404()
    {
        var restaurant = await CreateRestaurantAsync();
        var dishId = Guid.NewGuid();

        var problem = await ReadProblemAsync(
            await UpdateAsync(restaurant.Id, dishId, new { name = "Dal", price = 10m, category = "MainCourse" }),
            HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Dish '{dishId}' was not found.");
    }

    [Fact]
    public async Task Update_DishOfOtherRestaurant_Returns404AndLeavesItUnchanged()
    {
        var owner = await CreateRestaurantAsync("Saffron Table");
        var other = await CreateRestaurantAsync("Idli & Co");
        var dish = await CreateDishAsync(owner.Id);

        await ReadProblemAsync(
            await UpdateAsync(other.Id, dish.Id, new { name = "Hijacked", price = 1m, category = "Dessert" }),
            HttpStatusCode.NotFound);

        (await ReadAsync<DishDto>(await Client.GetAsync($"/api/restaurants/{owner.Id}/dishes/{dish.Id}", Ct))).ShouldBe(dish);
    }
}
