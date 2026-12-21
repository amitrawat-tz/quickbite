using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using QuickBite.Application.Dishes;
using QuickBite.Application.Restaurants;

namespace QuickBite.IntegrationTests.Support;

/// <summary>
/// Base for HTTP tests: a client on the shared API, an empty database at the start of every test,
/// and helpers that create test data through the public endpoints.
/// </summary>
public abstract class IntegrationTest(ApiFixture fixture) : IAsyncLifetime
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected ApiFixture Fixture { get; } = fixture;

    protected HttpClient Client { get; } = fixture.Factory.CreateClient();

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetDatabaseAsync();

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        response.StatusCode.ShouldBe(expected, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    protected static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        response.StatusCode.ShouldBe(expected, await response.Content.ReadAsStringAsync(Ct));
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        return await response.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);
    }

    protected async Task<RestaurantDto> CreateRestaurantAsync(string name = "Saffron Table", string city = "Bengaluru", bool open = false)
    {
        var restaurant = await ReadAsync<RestaurantDto>(
            await Client.PostAsJsonAsync("/api/restaurants", new { name, city }, Ct),
            HttpStatusCode.Created);

        if (open)
        {
            restaurant = await ReadAsync<RestaurantDto>(
                await Client.PutAsJsonAsync($"/api/restaurants/{restaurant.Id}/status", new { isOpen = true }, Ct));
        }

        return restaurant;
    }

    protected async Task<DishDto> CreateDishAsync(
        Guid restaurantId,
        string name = "Paneer Tikka",
        decimal price = 160m,
        string category = "Starter",
        bool available = true,
        bool? vegetarian = null)
    {
        var dish = await ReadAsync<DishDto>(
            await Client.PostAsJsonAsync($"/api/restaurants/{restaurantId}/dishes", new { name, price, category, isVegetarian = vegetarian }, Ct),
            HttpStatusCode.Created);

        if (!available)
        {
            dish = await ReadAsync<DishDto>(await Client.PutAsJsonAsync(
                $"/api/restaurants/{restaurantId}/dishes/{dish.Id}/availability", new { isAvailable = false }, Ct));
        }

        return dish;
    }
}
