using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

public class PlaceOrderTests(ApiFixture fixture) : OrderTest(fixture)
{
    private Task<HttpResponseMessage> PostJsonAsync(string json) =>
        Client.PostAsync("/api/orders", new StringContent(json, Encoding.UTF8, "application/json"), Ct);

    [Fact]
    public async Task Place_Valid_Returns201WithLocationAndTheOrder()
    {
        var response = await PostOrderAsync((PaneerTikka.Id, 2), (VegBiryani.Id, 1));
        var order = await ReadAsync<OrderDetailsDto>(response, HttpStatusCode.Created);

        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/orders/{order.Id}");
        order.Status.ShouldBe(OrderStatus.Placed);
        order.RestaurantId.ShouldBe(Restaurant.Id);
        order.RestaurantName.ShouldBe("Saffron Table");
        order.CustomerId.ShouldBe(Customer.Id);
        order.CustomerName.ShouldBe("Priya Sharma");
        order.PlacedAt.ShouldBe(QuickBiteApiFactory.StartTime);
        order.StatusChangedAt.ShouldBe(QuickBiteApiFactory.StartTime);
        order.Lines.ShouldBe(
        [
            new OrderLineDto(PaneerTikka.Id, "Paneer Tikka", 160.00m, 2, 320.00m),
            new OrderLineDto(VegBiryani.Id, "Veg Biryani", 249.99m, 1, 249.99m),
        ]);
        (order.Subtotal, order.DeliveryFee, order.Total).ShouldBe((569.99m, 0m, 569.99m));
        (await CountOrdersAsync()).ShouldBe(1);
    }

    // The three examples from the brief, with Saffron Table's prices.
    [Theory]
    [InlineData("paneer:2", "320.00", "40.00", "360.00")]
    [InlineData("biryani:1,butter:1", "499.99", "40.00", "539.99")]
    [InlineData("butter:2", "500.00", "0.00", "500.00")]
    public async Task Place_AppliesTheDeliveryFeeRule(string basket, string subtotal, string fee, string total)
    {
        var dishes = new Dictionary<string, Guid>
        {
            ["paneer"] = PaneerTikka.Id,
            ["biryani"] = VegBiryani.Id,
            ["butter"] = ButterChicken.Id,
        };
        var items = basket.Split(',')
            .Select(entry => entry.Split(':'))
            .Select(parts => (dishes[parts[0]], int.Parse(parts[1], CultureInfo.InvariantCulture)))
            .ToArray();

        var order = await PlaceOrderAsync(items);

        order.Subtotal.ShouldBe(decimal.Parse(subtotal, CultureInfo.InvariantCulture));
        order.DeliveryFee.ShouldBe(decimal.Parse(fee, CultureInfo.InvariantCulture));
        order.Total.ShouldBe(decimal.Parse(total, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Place_UsesTheConfiguredDeliveryFee()
    {
        await using var factory = Fixture.Factory.WithWebHostBuilder(builder => builder
            .UseSetting("DeliveryFee:Fee", "25")
            .UseSetting("DeliveryFee:FreeDeliveryThreshold", "1000"));
        using var client = factory.CreateClient();

        var order = await ReadAsync<OrderDetailsDto>(
            await client.PostAsJsonAsync(
                "/api/orders",
                new { customerId = Customer.Id, restaurantId = Restaurant.Id, items = new[] { new { dishId = ButterChicken.Id, quantity = 2 } } },
                Ct),
            HttpStatusCode.Created);

        (order.Subtotal, order.DeliveryFee, order.Total).ShouldBe((500m, 25m, 525m));
    }

    public static TheoryData<string, string, string> InvalidRequests() => new()
    {
        { """{ "items": [ { "dishId": "0193f5a8-0000-7000-8000-000000000001", "quantity": 1 } ] }""", "customerId", "Customer id is required." },
        { """{ "customerId": "0193f5a8-0000-7000-8000-000000000001", "items": [] }""", "restaurantId", "Restaurant id is required." },
        { """{ "customerId": "0193f5a8-0000-7000-8000-000000000001", "restaurantId": "0193f5a8-0000-7000-8000-000000000002", "items": [] }""", "items", "An order must contain between 1 and 20 different dishes." },
        { """{ "customerId": "0193f5a8-0000-7000-8000-000000000001", "restaurantId": "0193f5a8-0000-7000-8000-000000000002" }""", "items", "An order must contain between 1 and 20 different dishes." },
        { """{ "items": [ { "dishId": "0193f5a8-0000-7000-8000-000000000003", "quantity": 0 } ] }""", "items[0].quantity", "Quantity must be between 1 and 10." },
        { """{ "items": [ { "dishId": "0193f5a8-0000-7000-8000-000000000003", "quantity": 11 } ] }""", "items[0].quantity", "Quantity must be between 1 and 10." },
        { """{ "items": [ { "quantity": 1 } ] }""", "items[0].dishId", "Dish id is required." },
        { """{ "items": [ { "dishId": "0193f5a8-0000-7000-8000-000000000003" } ] }""", "items[0].quantity", "Quantity must be between 1 and 10." },
        { """{ "items": [ null ] }""", "items[0].dishId", "Dish id is required." },
        {
            """{ "items": [ { "dishId": "0193f5a8-0000-7000-8000-000000000003", "quantity": 1 }, { "dishId": "0193f5a8-0000-7000-8000-000000000003", "quantity": 2 } ] }""",
            "items",
            "Each dish can appear only once; increase its quantity instead."
        },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Place_InvalidRequest_Returns400AndSavesNothing(string json, string field, string message)
    {
        var problem = await ReadProblemAsync(await PostJsonAsync(json), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty(field).EnumerateArray().Select(e => e.GetString()).ShouldContain(message);
        (await CountOrdersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Place_TwentyOneDishes_Returns400()
    {
        var items = Enumerable.Range(0, 21).Select(_ => (Guid.NewGuid(), 1)).ToArray();

        var problem = await ReadProblemAsync(await PostOrderAsync(items), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty("items")[0].GetString()
            .ShouldBe("An order must contain between 1 and 20 different dishes.");
    }

    [Fact]
    public async Task Place_UnknownCustomer_Returns404()
    {
        var customerId = Guid.NewGuid();

        var problem = await ReadProblemAsync(
            await PostOrderForAsync(customerId, Restaurant.Id, (PaneerTikka.Id, 1)), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Customer '{customerId}' was not found.");
    }

    [Fact]
    public async Task Place_UnknownRestaurant_Returns404()
    {
        var restaurantId = Guid.NewGuid();

        var problem = await ReadProblemAsync(
            await PostOrderForAsync(Customer.Id, restaurantId, (PaneerTikka.Id, 1)), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Restaurant '{restaurantId}' was not found.");
    }

    [Fact]
    public async Task Place_ClosedRestaurant_Returns422AndSavesNothing()
    {
        await Client.PutAsJsonAsync($"/api/restaurants/{Restaurant.Id}/status", new { isOpen = false }, Ct);

        // The unknown dish is not reported: a closed restaurant is checked first.
        var problem = await ReadProblemAsync(
            await PostOrderAsync((PaneerTikka.Id, 1), (Guid.NewGuid(), 1)), HttpStatusCode.UnprocessableEntity);

        problem.GetProperty("title").GetString().ShouldBe("The restaurant is closed.");
        problem.GetProperty("detail").GetString().ShouldBe("Restaurant 'Saffron Table' is closed and is not accepting orders.");
        problem.GetProperty("restaurantId").GetGuid().ShouldBe(Restaurant.Id);
        (await CountOrdersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Place_ProblemDishes_Returns422ListingEveryOne()
    {
        var other = await CreateRestaurantAsync("Idli & Co", open: true);
        var dosa = await CreateDishAsync(other.Id, "Masala Dosa", 120m, "MainCourse");
        var roganJosh = await CreateDishAsync(Restaurant.Id, "Rogan Josh", 380m, "MainCourse", available: false);
        var missingId = Guid.NewGuid();

        var problem = await ReadProblemAsync(
            await PostOrderAsync((PaneerTikka.Id, 1), (missingId, 1), (dosa.Id, 2), (roganJosh.Id, 1)),
            HttpStatusCode.UnprocessableEntity);

        problem.GetProperty("title").GetString().ShouldBe("Some dishes cannot be ordered.");
        problem.GetProperty("detail").GetString().ShouldBe("3 of the requested dishes cannot be ordered from Saffron Table.");
        problem.GetProperty("problemDishes").EnumerateArray()
            .Select(d => (d.GetProperty("dishId").GetGuid(), d.GetProperty("dishName").GetString(), d.GetProperty("reason").GetString()))
            .ShouldBe(
            [
                (missingId, null, "NotFound"),
                (dosa.Id, "Masala Dosa", "DifferentRestaurant"),
                (roganJosh.Id, "Rogan Josh", "Unavailable"),
            ]);
        (await CountOrdersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Place_MalformedJson_Returns400()
    {
        var response = await PostJsonAsync("""{ "customerId": "not-a-guid" }""");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);
        problem.GetProperty("status").GetInt32().ShouldBe(400);
    }
}
