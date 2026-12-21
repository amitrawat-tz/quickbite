using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

/// <summary>
/// Every order test starts with Saffron Table open, three of its sample dishes on the menu (the prices
/// behind the brief's delivery fee examples) and one signed-up customer.
/// </summary>
public abstract class OrderTest(ApiFixture fixture) : IntegrationTest(fixture)
{
    protected RestaurantDto Restaurant { get; private set; } = null!;

    protected DishDto PaneerTikka { get; private set; } = null!;

    protected DishDto VegBiryani { get; private set; } = null!;

    protected DishDto ButterChicken { get; private set; } = null!;

    protected CustomerDto Customer { get; private set; } = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();

        Restaurant = await CreateRestaurantAsync(open: true);
        PaneerTikka = await CreateDishAsync(Restaurant.Id, "Paneer Tikka", 160m);
        VegBiryani = await CreateDishAsync(Restaurant.Id, "Veg Biryani", 249.99m, "MainCourse");
        ButterChicken = await CreateDishAsync(Restaurant.Id, "Butter Chicken", 250m, "MainCourse");
        Customer = await ReadAsync<CustomerDto>(
            await Client.PostAsJsonAsync("/api/customers", new { fullName = "Priya Sharma", email = "priya@example.com", phone = "9876543210" }, Ct),
            HttpStatusCode.Created);
    }

    protected Task<HttpResponseMessage> PostOrderAsync(params (Guid DishId, int Quantity)[] items) =>
        PostOrderForAsync(Customer.Id, Restaurant.Id, items);

    protected Task<HttpResponseMessage> PostOrderForAsync(Guid customerId, Guid restaurantId, params (Guid DishId, int Quantity)[] items) =>
        Client.PostAsJsonAsync(
            "/api/orders",
            new { customerId, restaurantId, items = items.Select(i => new { dishId = i.DishId, quantity = i.Quantity }) },
            Ct);

    protected async Task<OrderDetailsDto> PlaceOrderAsync(params (Guid DishId, int Quantity)[] items) =>
        await ReadAsync<OrderDetailsDto>(await PostOrderAsync(items), HttpStatusCode.Created);

    protected async Task<OrderDetailsDto> GetOrderAsync(Guid orderId) =>
        await ReadAsync<OrderDetailsDto>(await Client.GetAsync($"/api/orders/{orderId}", Ct));

    protected Task<HttpResponseMessage> PutStatusAsync(Guid orderId, string? status) =>
        Client.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status }, Ct);

    protected async Task<OrderStatusDto> AdvanceAsync(Guid orderId, string status) =>
        await ReadAsync<OrderStatusDto>(await PutStatusAsync(orderId, status));

    protected Task<HttpResponseMessage> CancelAsync(Guid orderId, string? reason = "Ordered by mistake") =>
        Client.PostAsJsonAsync($"/api/orders/{orderId}/cancel", new { reason }, Ct);

    protected async Task<int> CountOrdersAsync()
    {
        await using var db = Fixture.CreateDbContext();
        return await db.Orders.CountAsync(Ct);
    }
}
