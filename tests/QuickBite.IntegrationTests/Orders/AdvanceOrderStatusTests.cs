using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

public class AdvanceOrderStatusTests(ApiFixture fixture) : OrderTest(fixture)
{
    private static readonly DateTimeOffset Start = QuickBiteApiFactory.StartTime;

    [Fact]
    public async Task Advance_WalksTheOrderToDeliveredOneStepAtATime()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));

        string[] steps = ["Preparing", "OutForDelivery", "Delivered"];
        for (var i = 0; i < steps.Length; i++)
        {
            var changedAt = Start.AddMinutes(10 * (i + 1));
            Fixture.Factory.Clock.Set(changedAt);

            var status = await AdvanceAsync(order.Id, steps[i]);

            status.ShouldBe(new OrderStatusDto(order.Id, Enum.Parse<OrderStatus>(steps[i]), changedAt));
        }

        var details = await GetOrderAsync(order.Id);
        details.Status.ShouldBe(OrderStatus.Delivered);
        details.StatusChangedAt.ShouldBe(Start.AddMinutes(30));
        details.PlacedAt.ShouldBe(Start);
    }

    public static TheoryData<string[], string, string, string> RefusedMoves() => new()
    {
        { [], "OutForDelivery", "Placed", "Preparing" },
        { [], "Placed", "Placed", "Preparing" },
        { ["Preparing"], "Placed", "Preparing", "OutForDelivery" },
        { ["Preparing"], "Preparing", "Preparing", "OutForDelivery" },
        { ["Preparing"], "Delivered", "Preparing", "OutForDelivery" },
        { ["Preparing", "OutForDelivery"], "Cancelled", "OutForDelivery", "Delivered" },
    };

    // Skipping ahead, going back, repeating and cancelling through this endpoint are all conflicts.
    [Theory]
    [MemberData(nameof(RefusedMoves))]
    public async Task Advance_AnythingButTheNextStatus_Returns409(string[] before, string target, string current, string next)
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        foreach (var step in before)
        {
            await AdvanceAsync(order.Id, step);
        }

        var problem = await ReadProblemAsync(await PutStatusAsync(order.Id, target), HttpStatusCode.Conflict);

        problem.GetProperty("title").GetString().ShouldBe("Invalid order status change.");
        problem.GetProperty("detail").GetString().ShouldBe($"Order cannot move from {current} to {target}. The next status is {next}.");
        problem.GetProperty("currentStatus").GetString().ShouldBe(current);
        problem.GetProperty("allowedNextStatus").GetString().ShouldBe(next);
        (await GetOrderAsync(order.Id)).Status.ToString().ShouldBe(current);
    }

    [Fact]
    public async Task Advance_DeliveredOrder_Returns409()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        foreach (var step in new[] { "Preparing", "OutForDelivery", "Delivered" })
        {
            await AdvanceAsync(order.Id, step);
        }

        var problem = await ReadProblemAsync(await PutStatusAsync(order.Id, "Preparing"), HttpStatusCode.Conflict);

        problem.GetProperty("detail").GetString().ShouldBe("Order cannot move from Delivered to Preparing because Delivered is a final status.");
        problem.GetProperty("currentStatus").GetString().ShouldBe("Delivered");
        problem.GetProperty("allowedNextStatus").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Advance_UnknownOrder_Returns404()
    {
        var orderId = Guid.NewGuid();

        var problem = await ReadProblemAsync(await PutStatusAsync(orderId, "Preparing"), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Order '{orderId}' was not found.");
    }

    [Theory]
    [InlineData("Shipped")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Advance_InvalidStatusValue_Returns400(string? status)
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));

        var problem = await ReadProblemAsync(await PutStatusAsync(order.Id, status), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty("status")[0].GetString()
            .ShouldBe("Status must be one of: Placed, Preparing, OutForDelivery, Delivered, Cancelled.");
    }

    [Fact]
    public async Task Advance_StillWorksAfterTheRestaurantCloses()
    {
        var order = await PlaceOrderAsync((PaneerTikka.Id, 1));
        await Client.PutAsJsonAsync($"/api/restaurants/{Restaurant.Id}/status", new { isOpen = false }, Ct);

        var status = await AdvanceAsync(order.Id, "Preparing");

        status.Status.ShouldBe(OrderStatus.Preparing);
    }
}
