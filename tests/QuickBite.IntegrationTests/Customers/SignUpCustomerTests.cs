using System.Net;
using System.Net.Http.Json;
using QuickBite.Application.Customers;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Customers;

public class SignUpCustomerTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    private Task<HttpResponseMessage> SignUpAsync(object body) => Client.PostAsJsonAsync("/api/customers", body, Ct);

    [Fact]
    public async Task SignUp_ValidBody_Returns201WithLocation()
    {
        var response = await SignUpAsync(new { fullName = " Priya Sharma ", email = "Priya.Sharma@Example.com", phone = "9876543210" });

        var customer = await ReadAsync<CustomerDto>(response, HttpStatusCode.Created);
        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/customers/{customer.Id}");
        customer.ShouldBe(new CustomerDto(customer.Id, "Priya Sharma", "priya.sharma@example.com", "9876543210", QuickBiteApiFactory.StartTime));
    }

    public static TheoryData<object, string, string> InvalidBodies() => new()
    {
        { new { email = "a@b.in", phone = "9876543210" }, "fullName", "Full name is required." },
        { new { fullName = new string('p', 101), email = "a@b.in", phone = "9876543210" }, "fullName", "Full name must be at most 100 characters." },
        { new { fullName = "Priya", phone = "9876543210" }, "email", "Email is required." },
        { new { fullName = "Priya", email = "priya@example", phone = "9876543210" }, "email", "Email must be a valid email address." },
        { new { fullName = "Priya", email = "a@b.in" }, "phone", "Phone is required." },
        { new { fullName = "Priya", email = "a@b.in", phone = "98765 43210" }, "phone", "Phone must be exactly 10 digits." },
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task SignUp_InvalidField_Returns400(object body, string field, string message)
    {
        var problem = await ReadProblemAsync(await SignUpAsync(body), HttpStatusCode.BadRequest);

        problem.GetProperty("errors").GetProperty(field)[0].GetString().ShouldBe(message);
    }

    [Fact]
    public async Task SignUp_SameEmailDifferentCase_Returns409()
    {
        await ReadAsync<CustomerDto>(
            await SignUpAsync(new { fullName = "Priya Sharma", email = "priya@example.com", phone = "9876543210" }),
            HttpStatusCode.Created);

        var problem = await ReadProblemAsync(
            await SignUpAsync(new { fullName = "Someone Else", email = "PRIYA@Example.COM", phone = "9123456780" }),
            HttpStatusCode.Conflict);

        problem.GetProperty("title").GetString().ShouldBe("The email address is already registered.");
        problem.GetProperty("detail").GetString().ShouldBe("A customer with email 'priya@example.com' already exists.");
    }
}
