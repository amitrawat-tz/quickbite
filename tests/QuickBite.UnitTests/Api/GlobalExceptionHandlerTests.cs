using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using QuickBite.Api.Common;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Api;

public class GlobalExceptionHandlerTests
{
    private sealed class OrderLocked() : ConflictException("Order is locked.")
    {
        public override string Title => "Order locked.";

        public override IReadOnlyDictionary<string, object?> Extensions =>
            new Dictionary<string, object?> { ["currentStatus"] = "Preparing" };
    }

    private sealed class RestaurantShut() : BusinessRuleViolationException("Restaurant is closed.")
    {
        public override IReadOnlyDictionary<string, object?> Extensions =>
            new Dictionary<string, object?> { ["restaurantName"] = "Saffron Table" };
    }

    private readonly FakeLogger<GlobalExceptionHandler> _logger = new();

    private async Task<(int Status, JsonElement Body)> HandleAsync(Exception exception)
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = "POST";
        context.Request.Path = "/api/orders";
        context.Response.Body = new MemoryStream();

        var handler = new GlobalExceptionHandler(services.GetRequiredService<IProblemDetailsService>(), _logger);
        var handled = await handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        handled.ShouldBeTrue();
        context.Response.Body.Position = 0;
        var body = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        return (context.Response.StatusCode, body.RootElement);
    }

    [Fact]
    public async Task ValidationException_Returns400WithCamelCaseFieldErrors()
    {
        var exception = new ValidationException(
        [
            new ValidationFailure("Name", "Name is required."),
            new ValidationFailure("Name", "Name must be at most 100 characters."),
            new ValidationFailure("Items[0].Quantity", "Quantity must be between 1 and 10."),
        ]);

        var (status, body) = await HandleAsync(exception);

        status.ShouldBe(400);
        body.GetProperty("title").GetString().ShouldBe("One or more validation errors occurred.");
        var errors = body.GetProperty("errors");
        errors.GetProperty("name").GetArrayLength().ShouldBe(2);
        errors.GetProperty("items[0].quantity")[0].GetString().ShouldBe("Quantity must be between 1 and 10.");
    }

    [Fact]
    public async Task DomainValidationException_Returns400ForTheField()
    {
        var (status, body) = await HandleAsync(new DomainValidationException("Price", "Price must be greater than 0."));

        status.ShouldBe(400);
        body.GetProperty("errors").GetProperty("price")[0].GetString().ShouldBe("Price must be greater than 0.");
    }

    [Fact]
    public async Task NotFoundException_Returns404WithDetail()
    {
        var id = Guid.NewGuid();

        var (status, body) = await HandleAsync(new NotFoundException("Restaurant", id));

        status.ShouldBe(404);
        body.GetProperty("detail").GetString().ShouldBe($"Restaurant '{id}' was not found.");
        body.TryGetProperty("traceId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ConflictException_Returns409WithTitleAndExtensions()
    {
        var (status, body) = await HandleAsync(new OrderLocked());

        status.ShouldBe(409);
        body.GetProperty("title").GetString().ShouldBe("Order locked.");
        body.GetProperty("detail").GetString().ShouldBe("Order is locked.");
        body.GetProperty("currentStatus").GetString().ShouldBe("Preparing");
    }

    [Fact]
    public async Task BusinessRuleViolation_Returns422WithExtensions()
    {
        var (status, body) = await HandleAsync(new RestaurantShut());

        status.ShouldBe(422);
        body.GetProperty("title").GetString().ShouldBe("The request breaks a business rule.");
        body.GetProperty("restaurantName").GetString().ShouldBe("Saffron Table");
    }

    [Fact]
    public async Task UnexpectedException_Returns500WithoutDetailsAndLogsIt()
    {
        var exception = new InvalidOperationException("connection string leaked here");

        var (status, body) = await HandleAsync(exception);

        status.ShouldBe(500);
        body.GetProperty("title").GetString().ShouldBe("An unexpected error occurred.");
        body.TryGetProperty("detail", out _).ShouldBeFalse();
        body.GetRawText().ShouldNotContain("leaked");

        var log = _logger.LatestRecord;
        log.Level.ShouldBe(LogLevel.Error);
        log.Id.Id.ShouldBe(1000);
        log.Exception.ShouldBe(exception);
        log.Message.ShouldBe("Unhandled exception while processing POST /api/orders");
    }
}
