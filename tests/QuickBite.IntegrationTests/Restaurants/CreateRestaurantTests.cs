using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Restaurants;

public class CreateRestaurantTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Create_ValidBody_Returns201WithLocationAndClosedRestaurant()
    {
        var response = await Client.PostAsJsonAsync("/api/restaurants", new { name = " Saffron Table ", city = "Bengaluru" }, Ct);

        var restaurant = await ReadAsync<RestaurantDto>(response, HttpStatusCode.Created);
        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/restaurants/{restaurant.Id}");
        restaurant.Name.ShouldBe("Saffron Table");
        restaurant.City.ShouldBe("Bengaluru");
        restaurant.IsOpen.ShouldBeFalse();
        restaurant.JoinedAt.ShouldBe(QuickBiteApiFactory.StartTime);
        restaurant.JoinedAt.Offset.ShouldBe(TimeSpan.Zero);
    }

    public static TheoryData<object, string, string> InvalidBodies() => new()
    {
        { new { city = "Bengaluru" }, "name", "Name is required." },
        { new { name = "   ", city = "Bengaluru" }, "name", "Name is required." },
        { new { name = new string('n', 101), city = "Bengaluru" }, "name", "Name must be at most 100 characters." },
        { new { name = "Saffron Table" }, "city", "City is required." },
        { new { name = "Saffron Table", city = new string('c', 101) }, "city", "City must be at most 100 characters." },
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Create_InvalidBody_Returns400WithFieldError(object body, string field, string message)
    {
        var response = await Client.PostAsJsonAsync("/api/restaurants", body, Ct);

        var problem = await ReadProblemAsync(response, HttpStatusCode.BadRequest);
        problem.GetProperty("errors").GetProperty(field)[0].GetString().ShouldBe(message);
    }

    [Fact]
    public async Task Create_MalformedJson_Returns400()
    {
        using var content = new StringContent("{ \"name\": ", System.Text.Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/restaurants", content, Ct);

        await ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }
}
