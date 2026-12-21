using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

public class GetOrderDetailsTests(ApiFixture fixture) : OrderTest(fixture)
{
    [Fact]
    public async Task Get_ReturnsTheWholeOrderInOneQuery()
    {
        var placed = await PlaceOrderAsync((VegBiryani.Id, 1), (ButterChicken.Id, 1));
        Fixture.Factory.SqlCommands.Reset();

        var order = await GetOrderAsync(placed.Id);

        Fixture.Factory.SqlCommands.Count.ShouldBe(1);
        order.Id.ShouldBe(placed.Id);
        order.Status.ShouldBe(OrderStatus.Placed);
        order.RestaurantName.ShouldBe("Saffron Table");
        order.CustomerName.ShouldBe("Priya Sharma");
        order.PlacedAt.ShouldBe(QuickBiteApiFactory.StartTime);
        order.StatusChangedAt.ShouldBe(QuickBiteApiFactory.StartTime);
        order.Lines.ShouldBe(
        [
            new OrderLineDto(ButterChicken.Id, "Butter Chicken", 250.00m, 1, 250.00m),
            new OrderLineDto(VegBiryani.Id, "Veg Biryani", 249.99m, 1, 249.99m),
        ]);
        order.Lines.ShouldBe(placed.Lines);
        (order.Subtotal, order.DeliveryFee, order.Total).ShouldBe((499.99m, 40m, 539.99m));
    }

    // The two fields are always in the body, null until the order is cancelled.
    [Theory]
    [InlineData("Placed")]
    [InlineData("Delivered")]
    public async Task Get_OrderNotCancelled_HasNoCancellationDetails(string status)
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        if (status == "Delivered")
        {
            foreach (var next in new[] { "Preparing", "OutForDelivery", "Delivered" })
            {
                await AdvanceAsync(order.Id, next);
            }
        }

        var body = await ReadAsync<JsonElement>(await Client.GetAsync($"/api/orders/{order.Id}", Ct));

        body.GetProperty("status").GetString().ShouldBe(status);
        body.GetProperty("cancellationReason").ValueKind.ShouldBe(JsonValueKind.Null);
        body.GetProperty("cancelledAt").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Get_UnknownOrder_Returns404()
    {
        var orderId = Guid.NewGuid();

        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/orders/{orderId}", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Order '{orderId}' was not found.");
    }

    [Fact]
    public async Task LaterMenuAndRestaurantChanges_LeaveThePlacedOrderUnchanged()
    {
        var placed = await PlaceOrderAsync((PaneerTikka.Id, 2));

        await Client.PutAsJsonAsync(
            $"/api/restaurants/{Restaurant.Id}/dishes/{PaneerTikka.Id}",
            new { name = "Paneer Tikka Platter", price = 199m, category = "Starter" },
            Ct);
        await Client.PutAsJsonAsync($"/api/restaurants/{Restaurant.Id}/dishes/{PaneerTikka.Id}/availability", new { isAvailable = false }, Ct);
        await Client.PutAsJsonAsync($"/api/restaurants/{Restaurant.Id}/status", new { isOpen = false }, Ct);

        var order = await GetOrderAsync(placed.Id);

        order.Lines.ShouldBe([new OrderLineDto(PaneerTikka.Id, "Paneer Tikka", 160.00m, 2, 320.00m)]);
        (order.Subtotal, order.DeliveryFee, order.Total).ShouldBe((320m, 40m, 360m));
        order.Status.ShouldBe(OrderStatus.Placed);
    }
}
