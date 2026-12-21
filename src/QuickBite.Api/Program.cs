using System.Text.Json.Serialization;
using QuickBite.Api.Common;
using QuickBite.Application;
using QuickBite.Infrastructure;
using QuickBite.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

// Problem details are written with the minimal API options, so enum values in their extensions
// (an order status, a dish problem reason) need the same converter to come out as names.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "QuickBite API";
    document.Info.Description = ApiDescription.Markdown;
    return Task.CompletedTask;
}));

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddValidationDecorators();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    // Swagger UI reads the same document as Scalar, so the two can never describe different APIs.
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "QuickBite API v1");
        options.DocumentTitle = "QuickBite API";
        options.DisplayRequestDuration();
        options.EnableTryItOutByDefault();
    });
}

app.MapControllers();
app.MapHealthChecks("/health");

await app.Services.InitializeDatabaseAsync();

await app.RunAsync();
