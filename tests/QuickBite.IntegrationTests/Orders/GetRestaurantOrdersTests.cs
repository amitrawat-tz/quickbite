using System.Net;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Orders;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

public class GetRestaurantOrdersTests(ApiFixture fixture) : OrderTest(fixture)
{
    private async Task<PagedResult<RestaurantOrderSummaryDto>> OrdersAsync(string query = "") =>
        await ReadAsync<PagedResult<RestaurantOrderSummaryDto>>(
            await Client.GetAsync($"/api/restaurants/{Restaurant.Id}/orders{query}", Ct));

    private async Task<OrderDetailsDto> PlaceAtAsync(int minutes, params (Guid DishId, int Quantity)[] items)
    {
        Fixture.Factory.Clock.Set(QuickBiteApiFactory.StartTime.AddMinutes(minutes));
        return await PlaceOrderAsync(items);
    }

    [Fact]
    public async Task Orders_ListsIncomingOrdersNewestFirstWithCustomerName()
    {
        var first = await PlaceAtAsync(0, (PaneerTikka.Id, 2));
        var second = await PlaceAtAsync(30, (VegBiryani.Id, 1), (ButterChicken.Id, 1));

        var result = await OrdersAsync();

        result.Items.ShouldBe(
        [
            new RestaurantOrderSummaryDto(
                second.Id, Customer.Id, "Priya Sharma", 2, 539.99m, OrderStatus.Placed, second.PlacedAt, second.PlacedAt),
            new RestaurantOrderSummaryDto(
                first.Id, Customer.Id, "Priya Sharma", 1, 360.00m, OrderStatus.Placed, first.PlacedAt, first.PlacedAt),
        ]);
        (result.Page, result.PageSize, result.TotalCount, result.TotalPages).ShouldBe((1, 20, 2, 1));
    }

    [Fact]
    public async Task Orders_KitchenQueue_PlacedOnlyOldestFirst()
    {
        var oldest = await PlaceAtAsync(0, (PaneerTikka.Id, 1));
        var preparing = await PlaceAtAsync(10, (VegBiryani.Id, 1));
        var newest = await PlaceAtAsync(20, (ButterChicken.Id, 1));
        await AdvanceAsync(preparing.Id, "Preparing");

        var queue = await OrdersAsync("?status=placed&sortDirection=asc");

        queue.Items.Select(o => o.Id).ShouldBe([oldest.Id, newest.Id]);
    }

    [Fact]
    public async Task Orders_ShowsTheLatestStatusAndWhenItChanged()
    {
        var order = await PlaceAtAsync(0, (PaneerTikka.Id, 1));
        Fixture.Factory.Clock.Set(QuickBiteApiFactory.StartTime.AddMinutes(15));
        var advanced = await AdvanceAsync(order.Id, "Preparing");

        var row = (await OrdersAsync("?status=Preparing")).Items.ShouldHaveSingleItem();

        (row.Status, row.StatusChangedAt).ShouldBe((OrderStatus.Preparing, advanced.StatusChangedAt));
    }

    [Fact]
    public async Task Orders_ShowsOnlyThisRestaurantsOrders()
    {
        var mine = await PlaceOrderAsync((PaneerTikka.Id, 1));
        var other = await CreateRestaurantAsync("Idli & Co", open: true);
        var idli = await CreateDishAsync(other.Id, "Idli", 60m);
        (await PostOrderForAsync(Customer.Id, other.Id, (idli.Id, 1))).EnsureSuccessStatusCode();

        var result = await OrdersAsync();

        result.Items.Select(o => o.Id).ShouldBe([mine.Id]);
    }

    [Fact]
    public async Task Orders_IsPaged()
    {
        var orders = new List<OrderDetailsDto>();
        for (var i = 0; i < 3; i++)
        {
            orders.Add(await PlaceAtAsync(i, (PaneerTikka.Id, 1)));
        }

        var page2 = await OrdersAsync("?page=2&pageSize=2");

        page2.Items.Select(o => o.Id).ShouldBe([orders[0].Id]);
        (page2.TotalCount, page2.TotalPages).ShouldBe((3, 2));
    }

    [Fact]
    public async Task Orders_RestaurantWithoutOrders_GetsAnEmptyPage()
    {
        var result = await OrdersAsync();

        result.Items.ShouldBeEmpty();
        (result.TotalCount, result.TotalPages).ShouldBe((0, 0));
    }

    [Fact]
    public async Task Orders_UnknownRestaurant_Returns404()
    {
        var restaurantId = Guid.NewGuid();

        var problem = await ReadProblemAsync(
            await Client.GetAsync($"/api/restaurants/{restaurantId}/orders", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Restaurant '{restaurantId}' was not found.");
    }

    [Theory]
    [InlineData("?status=Lost", "status")]
    [InlineData("?sortDirection=oldest", "sortDirection")]
    [InlineData("?page=0", "page")]
    public async Task Orders_InvalidQuery_Returns400(string query, string field)
    {
        var problem = await ReadProblemAsync(
            await Client.GetAsync($"/api/restaurants/{Restaurant.Id}/orders{query}", Ct), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
    }
}
