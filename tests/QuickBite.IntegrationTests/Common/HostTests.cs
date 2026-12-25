using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Common;

public class HostTests(ApiFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Health_DatabaseUp_ReturnsHealthy()
    {
        var response = await Client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task OpenApiDocument_WhenEnabled_IsServed()
    {
        var response = await Client.GetAsync("/openapi/v1.json", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = await response.Content.ReadAsStringAsync(Ct);
        document.ShouldContain("\"openapi\"");
        document.ShouldContain("\"title\": \"QuickBite API\"");
    }

    [Fact]
    public async Task OpenApiDocument_IncludesXmlCommentsAsSummaries()
    {
        var document = await Client.GetStringAsync("/openapi/v1.json", Ct);

        document.ShouldContain("Onboard a restaurant (US-01). It starts closed.");
    }

    [Fact]
    public async Task OpenApiDocument_DishRequest_RequiresOnlyTheMandatoryFields()
    {
        using var document = JsonDocument.Parse(await Client.GetStringAsync("/openapi/v1.json", Ct));

        var required = document.RootElement
            .GetProperty("components").GetProperty("schemas").GetProperty("DishRequest").GetProperty("required")
            .EnumerateArray().Select(field => field.GetString());

        required.ShouldBe(["name", "price", "category"], ignoreOrder: true);
    }

    [Fact]
    public async Task SwaggerUi_WhenEnabled_IsServedAndReadsTheOpenApiDocument()
    {
        var page = await Client.GetAsync("/swagger/index.html", Ct);
        var config = await Client.GetStringAsync("/swagger/index.js", Ct);

        page.StatusCode.ShouldBe(HttpStatusCode.OK);
        config.ShouldContain("/openapi/v1.json");
    }

    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails()
    {
        var response = await Client.GetAsync("/api/nothing-here", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task NegativeDeliveryFee_StopsTheHostAtStartup()
    {
        await using var factory = Fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("DeliveryFee:Fee", "-5"));

        var ex = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        ex.Message.ShouldBe("DeliveryFee:Fee and DeliveryFee:FreeDeliveryThreshold must not be negative.");
    }
}
