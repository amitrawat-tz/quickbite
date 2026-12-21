using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Customers;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Customers;

public class BrowseCustomersTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private async Task<CustomerDto> SignUpAsync(string fullName, string email, int minutes)
    {
        Fixture.Factory.Clock.Set(QuickBiteApiFactory.StartTime.AddMinutes(minutes));
        return await ReadAsync<CustomerDto>(
            await Client.PostAsJsonAsync("/api/customers", new { fullName, email, phone = "9876543210" }, Ct),
            HttpStatusCode.Created);
    }

    private async Task<PagedResult<CustomerDto>> BrowseAsync(string query = "") =>
        await ReadAsync<PagedResult<CustomerDto>>(await Client.GetAsync($"/api/customers{query}", Ct));

    private async Task<(CustomerDto Priya, CustomerDto Rahul, CustomerDto Ananya)> SeedAsync() =>
        (await SignUpAsync("Priya Sharma", "priya@example.com", 0),
         await SignUpAsync("Rahul Verma", "rahul@example.com", 10),
         await SignUpAsync("Ananya Iyer", "ananya@example.com", 20));

    [Fact]
    public async Task Browse_ByDefault_ListsEveryoneByName()
    {
        var (priya, rahul, ananya) = await SeedAsync();

        var result = await BrowseAsync();

        result.Items.ShouldBe([ananya, priya, rahul]);
        (result.Page, result.PageSize, result.TotalCount, result.TotalPages).ShouldBe((1, 20, 3, 1));
    }

    [Theory]
    [InlineData("?sortBy=name&sortDirection=desc", "Rahul Verma,Priya Sharma,Ananya Iyer")]
    [InlineData("?sortBy=joinedAt", "Priya Sharma,Rahul Verma,Ananya Iyer")]
    [InlineData("?sortBy=JOINEDAT&sortDirection=desc", "Ananya Iyer,Rahul Verma,Priya Sharma")]
    public async Task Browse_Sorts(string query, string expectedNames)
    {
        await SeedAsync();

        var result = await BrowseAsync(query);

        string.Join(',', result.Items.Select(c => c.FullName)).ShouldBe(expectedNames);
    }

    [Fact]
    public async Task Browse_ByPartOfName_IgnoresCase()
    {
        var (_, rahul, _) = await SeedAsync();

        var result = await BrowseAsync("?name=VER");

        result.Items.ShouldBe([rahul]);
    }

    [Fact]
    public async Task Browse_NameWithWildcardCharacters_MatchesThemLiterally()
    {
        await SeedAsync();

        var result = await BrowseAsync("?name=%25");

        result.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Browse_ByEmail_FindsTheCustomerInAnyCase()
    {
        var (priya, _, _) = await SeedAsync();

        var result = await BrowseAsync("?email=PRIYA@Example.com");

        result.Items.ShouldBe([priya]);
    }

    [Fact]
    public async Task Browse_IsPaged()
    {
        var (priya, _, ananya) = await SeedAsync();

        var page1 = await BrowseAsync("?pageSize=2");
        var page2 = await BrowseAsync("?page=2&pageSize=2");

        page1.Items.ShouldBe([ananya, priya]);
        page2.Items.Select(c => c.FullName).ShouldBe(["Rahul Verma"]);
        (page2.TotalCount, page2.TotalPages).ShouldBe((3, 2));
    }

    [Theory]
    [InlineData("?sortBy=phone", "sortBy")]
    [InlineData("?sortDirection=up", "sortDirection")]
    [InlineData("?email=not-an-email", "email")]
    [InlineData("?pageSize=0", "pageSize")]
    public async Task Browse_InvalidQuery_Returns400(string query, string field)
    {
        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/customers{query}", Ct), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
    }
}
