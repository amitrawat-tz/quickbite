using Microsoft.Extensions.DependencyInjection;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Dishes;

public class DishRepositoryTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetByIdsAsync_LoadsTheDishesThatExistInOneQuery()
    {
        var restaurant = await CreateRestaurantAsync();
        var tikka = await CreateDishAsync(restaurant.Id, "Paneer Tikka", 160m);
        var biryani = await CreateDishAsync(restaurant.Id, "Veg Biryani", 249.99m);
        await CreateDishAsync(restaurant.Id, "Masala Chai", 40m);

        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDishRepository>();
        Fixture.Factory.SqlCommands.Reset();

        var dishes = await repository.GetByIdsAsync([tikka.Id, biryani.Id, Guid.NewGuid()], Ct);

        Fixture.Factory.SqlCommands.Count.ShouldBe(1);
        dishes.Select(d => d.Name).Order().ShouldBe(["Paneer Tikka", "Veg Biryani"]);
        dishes.Single(d => d.Id == biryani.Id).Price.ShouldBe(Money.Of(249.99m));
    }
}
