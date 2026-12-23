using System.Net;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Restaurants;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Restaurants;

public class BrowseRestaurantsTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    // Joined one day apart in this order, so name order and join order differ.
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await CreateAt("Tandoor Trail", "Delhi", open: true, day: 1);
        await CreateAt("Konkan Kitchen", "Mumbai", open: true, day: 2);
        await CreateAt("Idli & Co", "Bengaluru", open: false, day: 3);
        await CreateAt("Saffron Table", "Bengaluru", open: true, day: 4);
        await CreateAt("Chaat Corner", "Delhi", open: false, day: 5);
    }

    private async Task CreateAt(string name, string city, bool open, int day)
    {
        Fixture.Factory.Clock.Set(QuickBiteApiFactory.StartTime.AddDays(day));
        await CreateRestaurantAsync(name, city, open);
    }

    private async Task<PagedResult<RestaurantDto>> BrowseAsync(string query = "") =>
        await ReadAsync<PagedResult<RestaurantDto>>(await Client.GetAsync($"/api/restaurants{query}", Ct));

    private static string[] Names(PagedResult<RestaurantDto> page) => page.Items.Select(r => r.Name).ToArray();

    [Fact]
    public async Task Browse_NoParameters_ReturnsAllByNameAscendingIncludingClosed()
    {
        var page = await BrowseAsync();

        Names(page).ShouldBe(["Chaat Corner", "Idli & Co", "Konkan Kitchen", "Saffron Table", "Tandoor Trail"]);
        page.TotalCount.ShouldBe(5);
        page.Items.Count(r => !r.IsOpen).ShouldBe(2);
    }

    [Fact]
    public async Task Browse_ByCity_IgnoresCase()
    {
        Names(await BrowseAsync("?city=bengaluru")).ShouldBe(["Idli & Co", "Saffron Table"]);
    }

    [Theory]
    [InlineData("?city=Delh_")]
    [InlineData("?city=%25")]
    [InlineData("?city=Beng")]
    public async Task Browse_ByCity_MatchesTheWholeNameWithoutWildcards(string query)
    {
        (await BrowseAsync(query)).Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Browse_ByOpenStatus()
    {
        Names(await BrowseAsync("?isOpen=false")).ShouldBe(["Chaat Corner", "Idli & Co"]);
    }

    [Fact]
    public async Task Browse_ByCityAndOpenStatus()
    {
        Names(await BrowseAsync("?city=Delhi&isOpen=true")).ShouldBe(["Tandoor Trail"]);
    }

    [Theory]
    [InlineData("?sortBy=name&sortDirection=desc", new[] { "Tandoor Trail", "Saffron Table", "Konkan Kitchen", "Idli & Co", "Chaat Corner" })]
    [InlineData("?sortBy=joinedAt", new[] { "Tandoor Trail", "Konkan Kitchen", "Idli & Co", "Saffron Table", "Chaat Corner" })]
    [InlineData("?sortBy=JoinedAt&sortDirection=DESC", new[] { "Chaat Corner", "Saffron Table", "Idli & Co", "Konkan Kitchen", "Tandoor Trail" })]
    [InlineData("?sortBy=name&sortDirection=asc", new[] { "Chaat Corner", "Idli & Co", "Konkan Kitchen", "Saffron Table", "Tandoor Trail" })]
    public async Task Browse_Sorted_ReturnsExpectedOrder(string query, string[] expected)
    {
        Names(await BrowseAsync(query)).ShouldBe(expected);
    }

    [Theory]
    [InlineData("?sortBy=rating", "sortBy")]
    [InlineData("?sortDirection=up", "sortDirection")]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task Browse_InvalidParameters_Returns400(string query, string field)
    {
        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/restaurants{query}", Ct), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Browse_SecondPage_ReturnsRemainingItemsAndTotals()
    {
        var page = await BrowseAsync("?page=2&pageSize=2");

        Names(page).ShouldBe(["Konkan Kitchen", "Saffron Table"]);
        page.Page.ShouldBe(2);
        page.PageSize.ShouldBe(2);
        page.TotalCount.ShouldBe(5);
        page.TotalPages.ShouldBe(3);
    }

    [Fact]
    public async Task Browse_LargestPageNumber_ReturnsEmptyItemsWithTotals()
    {
        var page = await BrowseAsync($"?page={int.MaxValue}&pageSize=20");

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(5);
    }

    [Fact]
    public async Task Browse_PagePastTheEnd_ReturnsEmptyItemsWithTotals()
    {
        var page = await BrowseAsync("?page=9&pageSize=2");

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(5);
        page.TotalPages.ShouldBe(3);
    }
}
