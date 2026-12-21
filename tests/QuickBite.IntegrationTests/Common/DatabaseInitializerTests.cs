using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Common;

public class DatabaseInitializerTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Startup_WithSeedingOn_LoadsSampleDataOnlyOnce()
    {
        await using var seededApi = Fixture.Factory.WithWebHostBuilder(b => b.UseSetting("Database:SeedSampleData", "true"));

        // Starting the host runs the initializer: migrations (already applied) and then the seeder.
        seededApi.CreateClient().Dispose();

        await using var scope = seededApi.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuickBiteDbContext>();
        (await db.Restaurants.CountAsync(Ct)).ShouldBe(6);
        (await db.Restaurants.CountAsync(r => r.IsOpen, Ct)).ShouldBe(4);
        (await db.Dishes.CountAsync(Ct)).ShouldBe(34);
        (await db.Dishes.CountAsync(d => !d.IsAvailable, Ct)).ShouldBe(6);
        (await db.Dishes.CountAsync(d => d.IsVegetarian, Ct)).ShouldBe(26);
        (await db.Customers.CountAsync(Ct)).ShouldBe(3);

        var orders = await db.Orders.Include(o => o.Lines).OrderBy(o => o.PlacedAt).ToListAsync(Ct);
        orders.Select(o => o.Status).ShouldBe(
            [OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Preparing, OrderStatus.Placed]);
        orders.Select(o => o.Total.Amount).ShouldBe([360.00m, 350.00m, 329.99m, 500.00m]); // fee 40 below 500, free from 500
        orders.ShouldAllBe(o => o.StatusChangedAt >= o.PlacedAt);
        orders[0].StatusChangedAt.ShouldBe(orders[0].PlacedAt.AddMinutes(45)); // three steps, 15 minutes apart
        orders[1].CancellationReason.ShouldBe("Ordered to the wrong address.");
        orders[1].CancelledAt.ShouldNotBeNull();
        orders.Where(o => o.Status != OrderStatus.Cancelled).ShouldAllBe(o => o.CancellationReason == null);

        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(Ct);
        (await db.Restaurants.CountAsync(Ct)).ShouldBe(6);
        (await db.Orders.CountAsync(Ct)).ShouldBe(4);
    }

    [Fact]
    public async Task SampleOrders_ShowInHistoryAndTheKitchenQueue()
    {
        await using var seededApi = Fixture.Factory.WithWebHostBuilder(b => b.UseSetting("Database:SeedSampleData", "true"));
        using var client = seededApi.CreateClient();

        var rahul = (await ReadAsync<PagedResult<CustomerDto>>(
            await client.GetAsync("/api/customers?email=rahul.verma@example.com", Ct))).Items.ShouldHaveSingleItem();
        var history = await ReadAsync<PagedResult<OrderSummaryDto>>(await client.GetAsync($"/api/customers/{rahul.Id}/orders", Ct));
        history.Items.Select(o => (o.RestaurantName, o.Status)).ShouldBe(
            [("Saffron Table", OrderStatus.Preparing), ("Tandoor Trail", OrderStatus.Delivered)]); // newest first

        var saffron = (await ReadAsync<PagedResult<RestaurantDto>>(
            await client.GetAsync("/api/restaurants?city=Bengaluru", Ct))).Items.Single(r => r.Name == "Saffron Table");
        var queue = await ReadAsync<PagedResult<RestaurantOrderSummaryDto>>(
            await client.GetAsync($"/api/restaurants/{saffron.Id}/orders?sortDirection=asc", Ct));
        queue.Items.Select(o => (o.CustomerName, o.Status)).ShouldBe(
            [("Rahul Verma", OrderStatus.Preparing), ("Priya Sharma", OrderStatus.Placed)]); // oldest first
    }
}
