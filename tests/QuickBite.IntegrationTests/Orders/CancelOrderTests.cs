using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

public class CancelOrderTests(ApiFixture fixture) : OrderTest(fixture)
{
    [Fact]
    public async Task Cancel_PlacedOrder_StoresTheReasonAndTime()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        var cancelledAt = QuickBiteApiFactory.StartTime.AddMinutes(3);
        Fixture.Factory.Clock.Set(cancelledAt);

        var status = await ReadAsync<OrderStatusDto>(await CancelAsync(order.Id, "  Ordered from the wrong address  "));

        status.ShouldBe(new OrderStatusDto(order.Id, OrderStatus.Cancelled, cancelledAt));
        var details = await GetOrderAsync(order.Id);
        (details.Status, details.StatusChangedAt).ShouldBe((OrderStatus.Cancelled, cancelledAt));
        (details.CancellationReason, details.CancelledAt).ShouldBe(("Ordered from the wrong address", cancelledAt));
        (details.Subtotal, details.Total).ShouldBe((order.Subtotal, order.Total));
    }

    [Theory]
    [InlineData("no body", "Cancellation reason is required.")]
    [InlineData("{}", "Cancellation reason is required.")]
    [InlineData("blank", "Cancellation reason is required.")]
    [InlineData("251 characters", "Cancellation reason must be at most 250 characters.")]
    public async Task Cancel_WithoutReason_Returns400(string body, string message)
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        var url = $"/api/orders/{order.Id}/cancel";

        var response = body switch
        {
            "no body" => await Client.PostAsync(url, content: null, Ct),
            "{}" => await Client.PostAsJsonAsync(url, new { }, Ct),
            "blank" => await CancelAsync(order.Id, "   "),
            _ => await CancelAsync(order.Id, new string('r', 251)),
        };

        var problem = await ReadProblemAsync(response, HttpStatusCode.BadRequest);
        problem.GetProperty("errors").GetProperty("reason")[0].GetString().ShouldBe(message);
        var details = await GetOrderAsync(order.Id);
        (details.Status, details.CancellationReason, details.CancelledAt).ShouldBe((OrderStatus.Placed, null, null));
    }

    // The request is checked before the order is looked up, as with every other endpoint.
    [Fact]
    public async Task Cancel_UnknownOrderWithoutReason_Returns400()
    {
        var problem = await ReadProblemAsync(await CancelAsync(Guid.NewGuid(), reason: null), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty("reason")[0].GetString().ShouldBe("Cancellation reason is required.");
    }

    // The brief's Figure 4: the kitchen has started, so the customer can no longer cancel.
    [Fact]
    public async Task Cancel_AfterPreparingStarted_Returns409WithTheReason()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 2));
        await AdvanceAsync(order.Id, "Preparing");

        var problem = await ReadProblemAsync(await CancelAsync(order.Id), HttpStatusCode.Conflict);

        problem.GetProperty("title").GetString().ShouldBe("The order cannot be cancelled.");
        problem.GetProperty("detail").GetString()
            .ShouldBe("Order cannot be cancelled because it is already Preparing. Orders can only be cancelled while Placed.");
        problem.GetProperty("currentStatus").GetString().ShouldBe("Preparing");
        var details = await GetOrderAsync(order.Id);
        (details.Status, details.CancellationReason, details.CancelledAt).ShouldBe((OrderStatus.Preparing, null, null));
    }

    [Fact]
    public async Task Cancel_Twice_Returns409()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        (await CancelAsync(order.Id, "Ordered by mistake")).EnsureSuccessStatusCode();

        var problem = await ReadProblemAsync(await CancelAsync(order.Id, "Changed my mind"), HttpStatusCode.Conflict);

        problem.GetProperty("currentStatus").GetString().ShouldBe("Cancelled");
        (await GetOrderAsync(order.Id)).CancellationReason.ShouldBe("Ordered by mistake");
    }

    [Fact]
    public async Task CancelledOrder_CannotBeAdvanced()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        (await CancelAsync(order.Id)).EnsureSuccessStatusCode();

        var problem = await ReadProblemAsync(await PutStatusAsync(order.Id, "Preparing"), HttpStatusCode.Conflict);

        problem.GetProperty("detail").GetString().ShouldBe("Order cannot move from Cancelled to Preparing because Cancelled is a final status.");
    }

    [Fact]
    public async Task Cancel_UnknownOrder_Returns404()
    {
        var orderId = Guid.NewGuid();

        var problem = await ReadProblemAsync(await CancelAsync(orderId), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Order '{orderId}' was not found.");
    }
}
