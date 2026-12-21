using System.Net;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Dishes;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Dishes;

public class BrowseMenuTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private Guid _restaurantId;

    // Saffron Table's sample menu, plus a dish at another restaurant that must never show up.
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _restaurantId = (await CreateRestaurantAsync("Saffron Table")).Id;
        await CreateDishAsync(_restaurantId, "Paneer Tikka", 160.00m, "Starter", vegetarian: true);
        await CreateDishAsync(_restaurantId, "Veg Biryani", 249.99m, "MainCourse", vegetarian: true);
        await CreateDishAsync(_restaurantId, "Butter Chicken", 250.00m, "MainCourse", vegetarian: false);
        await CreateDishAsync(_restaurantId, "Gulab Jamun", 90.00m, "Dessert", vegetarian: true);
        await CreateDishAsync(_restaurantId, "Masala Chai", 40.00m, "Beverage", vegetarian: true);
        await CreateDishAsync(_restaurantId, "Rogan Josh", 380.00m, "MainCourse", available: false);

        var other = await CreateRestaurantAsync("Idli & Co");
        await CreateDishAsync(other.Id, "Masala Dosa", 120.00m, "MainCourse");
    }

    private async Task<PagedResult<DishDto>> BrowseAsync(string query = "") =>
        await ReadAsync<PagedResult<DishDto>>(await Client.GetAsync($"/api/restaurants/{_restaurantId}/dishes{query}", Ct));

    private static string[] Names(PagedResult<DishDto> page) => page.Items.Select(d => d.Name).ToArray();

    [Fact]
    public async Task Browse_NoSort_DefaultsToNameAscendingAndIncludesUnavailable()
    {
        var page = await BrowseAsync();

        Names(page).ShouldBe(["Butter Chicken", "Gulab Jamun", "Masala Chai", "Paneer Tikka", "Rogan Josh", "Veg Biryani"]);
        page.TotalCount.ShouldBe(6);
    }

    [Fact]
    public async Task Browse_ByCategory()
    {
        Names(await BrowseAsync("?category=mainCourse")).ShouldBe(["Butter Chicken", "Rogan Josh", "Veg Biryani"]);
    }

    [Fact]
    public async Task Browse_ByMaxPrice_IsInclusive()
    {
        Names(await BrowseAsync("?maxPrice=250&sortBy=price")).ShouldBe(
            ["Masala Chai", "Gulab Jamun", "Paneer Tikka", "Veg Biryani", "Butter Chicken"]);
    }

    [Fact]
    public async Task Browse_AvailableOnly()
    {
        Names(await BrowseAsync("?availableOnly=true")).ShouldNotContain("Rogan Josh");
        (await BrowseAsync("?availableOnly=false")).TotalCount.ShouldBe(6);
    }

    [Fact]
    public async Task Browse_EveryDishShowsWhetherItIsVegetarian()
    {
        (await BrowseAsync()).Items.Select(d => (d.Name, d.IsVegetarian)).ShouldBe(
        [
            ("Butter Chicken", false), ("Gulab Jamun", true), ("Masala Chai", true),
            ("Paneer Tikka", true), ("Rogan Josh", false), ("Veg Biryani", true),
        ]);
    }

    [Fact]
    public async Task Browse_VegetarianOnly_ReturnsOnlyVegetarianDishes()
    {
        Names(await BrowseAsync("?vegetarianOnly=true")).ShouldBe(["Gulab Jamun", "Masala Chai", "Paneer Tikka", "Veg Biryani"]);
        (await BrowseAsync("?vegetarianOnly=false")).TotalCount.ShouldBe(6);
    }

    [Theory]
    [InlineData("?vegetarianOnly=true&category=MainCourse", new[] { "Veg Biryani" })]
    [InlineData("?vegetarianOnly=true&maxPrice=100&sortBy=price&sortDirection=desc", new[] { "Gulab Jamun", "Masala Chai" })]
    public async Task Browse_VegetarianOnlyWithOtherFilters(string query, string[] expected)
    {
        Names(await BrowseAsync(query)).ShouldBe(expected);
    }

    [Fact]
    public async Task Browse_VegetarianAndAvailableOnly_LeavesOutVegetarianDishesOffSale()
    {
        await CreateDishAsync(_restaurantId, "Kheer", 80.00m, "Dessert", available: false, vegetarian: true);

        Names(await BrowseAsync("?vegetarianOnly=true&availableOnly=true&maxPrice=200&sortBy=price"))
            .ShouldBe(["Masala Chai", "Gulab Jamun", "Paneer Tikka"]);
    }

    [Fact]
    public async Task Browse_AllFiltersCombined()
    {
        Names(await BrowseAsync("?category=MainCourse&maxPrice=400&availableOnly=true&sortBy=price&sortDirection=desc"))
            .ShouldBe(["Butter Chicken", "Veg Biryani"]);
    }

    [Theory]
    [InlineData("?sortBy=price", new[] { "Masala Chai", "Gulab Jamun", "Paneer Tikka", "Veg Biryani", "Butter Chicken", "Rogan Josh" })]
    [InlineData("?sortBy=Price&sortDirection=desc", new[] { "Rogan Josh", "Butter Chicken", "Veg Biryani", "Paneer Tikka", "Gulab Jamun", "Masala Chai" })]
    [InlineData("?sortBy=name&sortDirection=DESC", new[] { "Veg Biryani", "Rogan Josh", "Paneer Tikka", "Masala Chai", "Gulab Jamun", "Butter Chicken" })]
    public async Task Browse_SortedBy_ReturnsExpectedOrder(string query, string[] expected)
    {
        Names(await BrowseAsync(query)).ShouldBe(expected);
    }

    [Theory]
    [InlineData("?sortBy=rating", "sortBy")]
    [InlineData("?sortDirection=sideways", "sortDirection")]
    [InlineData("?category=Soup", "category")]
    [InlineData("?maxPrice=0", "maxPrice")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?vegetarianOnly=maybe", "VegetarianOnly")]
    public async Task Browse_InvalidParameters_Returns400(string query, string field)
    {
        var problem = await ReadProblemAsync(
            await Client.GetAsync($"/api/restaurants/{_restaurantId}/dishes{query}", Ct), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Browse_SecondPage_ReturnsTotals()
    {
        var page = await BrowseAsync("?sortBy=price&page=2&pageSize=4");

        Names(page).ShouldBe(["Butter Chicken", "Rogan Josh"]);
        page.TotalCount.ShouldBe(6);
        page.TotalPages.ShouldBe(2);
    }

    [Fact]
    public async Task Browse_NoMatches_ReturnsEmptyPage()
    {
        var page = await BrowseAsync("?maxPrice=10");

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
        page.TotalPages.ShouldBe(0);
    }

    [Fact]
    public async Task Browse_UnknownRestaurant_Returns404()
    {
        var id = Guid.NewGuid();

        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/restaurants/{id}/dishes", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Restaurant '{id}' was not found.");
    }
}
