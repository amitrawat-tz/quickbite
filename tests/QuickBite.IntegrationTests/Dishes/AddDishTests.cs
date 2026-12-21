using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuickBite.Application.Dishes;
using QuickBite.Domain.Dishes;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Dishes;

public class AddDishTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private Task<HttpResponseMessage> AddAsync(Guid restaurantId, object body) =>
        Client.PostAsJsonAsync($"/api/restaurants/{restaurantId}/dishes", body, Ct);

    [Fact]
    public async Task Add_ValidBody_Returns201WithLocationAndAvailableDish()
    {
        var restaurant = await CreateRestaurantAsync();

        var response = await AddAsync(restaurant.Id, new
        {
            name = " Veg Biryani ",
            description = "Basmati rice with vegetables",
            price = 249.99m,
            category = "MainCourse",
        });

        var dish = await ReadAsync<DishDto>(response, HttpStatusCode.Created);
        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}");
        dish.ShouldBe(new DishDto(dish.Id, restaurant.Id, "Veg Biryani", "Basmati rice with vegetables", 249.99m, DishCategory.MainCourse, true, false));

        var fetched = await ReadAsync<DishDto>(await Client.GetAsync(response.Headers.Location, Ct));
        fetched.ShouldBe(dish);
    }

    [Fact]
    public async Task Add_VegetarianDish_ReturnsTheFlag()
    {
        var restaurant = await CreateRestaurantAsync();

        var response = await AddAsync(restaurant.Id, new { name = "Dal Makhani", price = 220m, category = "MainCourse", isVegetarian = true });

        (await ReadAsync<DishDto>(response, HttpStatusCode.Created)).IsVegetarian.ShouldBeTrue();
        (await ReadAsync<DishDto>(await Client.GetAsync(response.Headers.Location, Ct))).IsVegetarian.ShouldBeTrue();
    }

    // What a client written for Sprint 1 sends: no flag at all.
    [Fact]
    public async Task Add_WithoutVegetarianFlag_IsNotVegetarian()
    {
        var restaurant = await CreateRestaurantAsync();

        var dish = await ReadAsync<DishDto>(
            await AddAsync(restaurant.Id, new { name = "Butter Chicken", price = 250m, category = "MainCourse" }), HttpStatusCode.Created);

        dish.IsVegetarian.ShouldBeFalse();
    }

    [Fact]
    public async Task Add_NonBooleanVegetarianFlag_Returns400()
    {
        var restaurant = await CreateRestaurantAsync();

        var problem = await ReadProblemAsync(
            await AddAsync(restaurant.Id, new { name = "Dal", price = 200m, category = "MainCourse", isVegetarian = "yes" }),
            HttpStatusCode.BadRequest);

        problem.GetProperty("errors").EnumerateObject().Select(e => e.Name)
            .ShouldContain(name => name.Contains("isVegetarian", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Add_ThreeDecimalPrice_IsRoundedAndReturnedWithTwoDecimals()
    {
        var restaurant = await CreateRestaurantAsync();

        var response = await AddAsync(restaurant.Id, new { name = "Thali", price = 99.999m, category = "MainCourse" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        json.GetProperty("price").GetRawText().ShouldBe("100.00");
    }

    [Fact]
    public async Task Add_PriceKeepsTwoDecimalsAfterTheDatabaseRoundTrip()
    {
        var restaurant = await CreateRestaurantAsync();
        var dish = await CreateDishAsync(restaurant.Id, price: 40m);

        var json = await Client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}", Ct);

        json.GetProperty("price").GetRawText().ShouldBe("40.00");
        json.GetProperty("category").GetString().ShouldBe("Starter");
    }

    public static TheoryData<object, string, string> InvalidBodies() => new()
    {
        { new { price = 10m, category = "Starter" }, "name", "Name is required." },
        { new { name = new string('n', 101), price = 10m, category = "Starter" }, "name", "Name must be at most 100 characters." },
        { new { name = "Dal", description = new string('d', 501), price = 10m, category = "Starter" }, "description", "Description must be at most 500 characters." },
        { new { name = "Dal", category = "Starter" }, "price", "Price is required." },
        { new { name = "Dal", price = 0m, category = "Starter" }, "price", "Price must be greater than 0 and at most 10000." },
        { new { name = "Dal", price = 0.004m, category = "Starter" }, "price", "Price must be greater than 0 and at most 10000." },
        { new { name = "Dal", price = 10000.01m, category = "Starter" }, "price", "Price must be greater than 0 and at most 10000." },
        { new { name = "Dal", price = 10m }, "category", "Category is required." },
        { new { name = "Dal", price = 10m, category = "Soup" }, "category", "Category must be one of: Starter, MainCourse, Dessert, Beverage." },
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Add_InvalidBody_Returns400WithFieldError(object body, string field, string message)
    {
        var restaurant = await CreateRestaurantAsync();

        var problem = await ReadProblemAsync(await AddAsync(restaurant.Id, body), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty(field)[0].GetString().ShouldBe(message);
    }

    [Fact]
    public async Task Add_MaximumPrice_IsAccepted()
    {
        var restaurant = await CreateRestaurantAsync();

        var dish = await ReadAsync<DishDto>(
            await AddAsync(restaurant.Id, new { name = "Feast", price = 10000.004m, category = "MainCourse" }),
            HttpStatusCode.Created);

        dish.Price.ShouldBe(10000.00m);
    }

    [Fact]
    public async Task Add_UnknownRestaurant_Returns404()
    {
        var id = Guid.NewGuid();

        var problem = await ReadProblemAsync(
            await AddAsync(id, new { name = "Dal", price = 10m, category = "MainCourse" }), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Restaurant '{id}' was not found.");
    }

    [Fact]
    public async Task GetDish_UnderAnotherRestaurant_Returns404()
    {
        var owner = await CreateRestaurantAsync("Saffron Table");
        var other = await CreateRestaurantAsync("Idli & Co");
        var dish = await CreateDishAsync(owner.Id);

        var problem = await ReadProblemAsync(
            await Client.GetAsync($"/api/restaurants/{other.Id}/dishes/{dish.Id}", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Dish '{dish.Id}' was not found.");
    }
}
