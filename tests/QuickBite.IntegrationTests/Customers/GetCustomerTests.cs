using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Customers;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Customers;

public class GetCustomerTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task GetById_Existing_Returns200()
    {
        var created = await ReadAsync<CustomerDto>(
            await Client.PostAsJsonAsync("/api/customers", new { fullName = "Rahul Verma", email = "rahul@example.com", phone = "9876543211" }, Ct),
            HttpStatusCode.Created);

        var fetched = await ReadAsync<CustomerDto>(await Client.GetAsync($"/api/customers/{created.Id}", Ct));

        fetched.ShouldBe(created);
    }

    [Fact]
    public async Task GetById_Unknown_Returns404()
    {
        var id = Guid.NewGuid();

        var problem = await ReadProblemAsync(await Client.GetAsync($"/api/customers/{id}", Ct), HttpStatusCode.NotFound);

        problem.GetProperty("detail").GetString().ShouldBe($"Customer '{id}' was not found.");
    }
}
