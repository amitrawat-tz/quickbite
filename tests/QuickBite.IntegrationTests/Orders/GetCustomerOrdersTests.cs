using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Customers;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

public class GetCustomerOrdersTests(ApiFixture fixture) : OrderTest(fixture)
{
    private async Task<PagedResult<OrderSummaryDto>> HistoryAsync(string query = "") =>
        await ReadAsync<PagedResult<OrderSummaryDto>>(await Client.GetAsync($"/api/customers/{Customer.Id}/orders{query}", Ct));

    /// <summary>Places an order a given number of minutes after the start time.</summary>
    private async Task<OrderDetailsDto> PlaceAtAsync(int minutes, params (Guid DishId, int Quantity)[] items)
    {
        Fixture.Factory.Clock.Set(QuickBiteApiFactory.StartTime.AddMinutes(minutes));
        return await PlaceOrderAsync(items);
    }

    [Fact]
    public async Task History_ListsOrdersNewestFirstWithoutLines()
    {
        var first = await PlaceAtAsync(0, (PaneerTikka.Id, 1));
        var second = await PlaceAtAsync(30, (PaneerTikka.Id, 1), (VegBiryani.Id, 2), (ButterChicken.Id, 1));
        var third = await PlaceAtAsync(60, (ButterChicken.Id, 2));

        var history = await HistoryAsync();

        history.Items.ShouldBe(
        [
            new OrderSummaryDto(third.Id, Restaurant.Id, "Saffron Table", 1, 500.00m, OrderStatus.Placed, third.PlacedAt),
            new OrderSummaryDto(second.Id, Restaurant.Id, "Saffron Table", 3, 909.98m, OrderStatus.Placed, second.PlacedAt),
            new OrderSummaryDto(first.Id, Restaurant.Id, "Saffron Table", 1, 200.00m, OrderStatus.Placed, first.PlacedAt),
        ]);
        (history.Page, history.PageSize, history.TotalCount, history.TotalPages).ShouldBe((1, 20, 3, 1));
    }

    [Fact]
    public async Task History_OrdersPlacedAtTheSameTime_AreSortedById()
    {
        var a = await PlaceOrderAsync((PaneerTikka.Id, 1));
        var b = await PlaceOrderAsync((VegBiryani.Id, 1));
        var c = await PlaceOrderAsync((ButterChicken.Id, 1));

        var history = await HistoryAsync();

        // PostgreSQL orders uuids by their bytes, which is the order of their text form.
        history.Items.Select(o => o.Id).ShouldBe(
            new[] { a.Id, b.Id, c.Id }.OrderByDescending(id => id.ToString(), StringComparer.Ordinal));
    }

    [Fact]
    public async Task History_IsPaged()
    {
        var orders = new List<OrderDetailsDto>();
        for (var i = 0; i < 3; i++)
        {
            orders.Add(await PlaceAtAsync(i, (PaneerTikka.Id, 1)));
        }

        var page1 = await HistoryAsync("?page=1&pageSize=2");
        var page2 = await HistoryAsync("?page=2&pageSize=2");

        page1.Items.Select(o => o.Id).ShouldBe([orders[2].Id, orders[1].Id]);
        page2.Items.Select(o => o.Id).ShouldBe([orders[0].Id]);
        (page2.TotalCount, page2.TotalPages).ShouldBe((3, 2));
    }

    [Fact]
    public async Task History_FiltersByStatus()
    {
        var kept = await PlaceAtAsync(0, (PaneerTikka.Id, 1));
        var cancelled = await PlaceAtAsync(5, (VegBiryani.Id, 1));
        (await CancelAsync(cancelled.Id)).EnsureSuccessStatusCode();

        var cancelledOnly = await HistoryAsync("?status=cancelled");
        var placedOnly = await HistoryAsync("?status=Placed");

        cancelledOnly.Items.Select(o => (o.Id, o.Status)).ShouldBe([(cancelled.Id, OrderStatus.Cancelled)]);
        placedOnly.Items.Select(o => o.Id).ShouldBe([kept.Id]);
    }

    [Fact]
    public async Task History_ShowsOnlyThisCustomersOrders()
    {
        var mine = await PlaceOrderAsync((PaneerTikka.Id, 1));
        var other = await ReadAsync<CustomerDto>(
            await Client.PostAsJsonAsync("/api/customers", new { fullName = "Rahul Verma", email = "rahul@example.com", phone = "9876543211" }, Ct),
            HttpStatusCode.Created);
        (await PostOrderForAsync(other.Id, Restaurant.Id, (VegBiryani.Id, 1))).EnsureSuccessStatusCode();

        var history = await HistoryAsync();

        history.Items.Select(o => o.Id).ShouldBe([mine.Id]);
    }

    [Fact]
    public async Task History_CustomerWithoutOrders_GetsAnEmptyPage()
    {
        var history = await HistoryAsync();

        history.Items.ShouldBeEmpty();
        (history.TotalCount, history.TotalPages).ShouldBe((0, 0));
    }

    [Fact]
    public async Task History_UnknownCustomer_Returns404()
    {
        var customerId = Guid.NewGuid();

        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/customers/{customerId}/orders", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Customer '{customerId}' was not found.");
    }

    [Theory]
    [InlineData("?status=Lost", "status")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task History_InvalidQuery_Returns400(string query, string field)
    {
        var problem = await ReadProblemAsync(
            await Client.GetAsync($"/api/customers/{Customer.Id}/orders{query}", Ct), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
    }
}
