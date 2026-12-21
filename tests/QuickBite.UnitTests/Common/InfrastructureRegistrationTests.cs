using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Validation;
using QuickBite.Infrastructure;

namespace QuickBite.UnitTests.Common;

public class InfrastructureRegistrationTests
{
    [Fact]
    public void AddInfrastructure_WithoutConnectionString_FailsFast()
    {
        var configuration = new ConfigurationBuilder().Build();

        var ex = Should.Throw<InvalidOperationException>(() => new ServiceCollection().AddInfrastructure(configuration));

        ex.Message.ShouldBe("Connection string 'QuickBite' is not configured.");
    }

    public static TheoryData<Type> HandlerInterfaces()
    {
        var data = new TheoryData<Type>();
        var interfaces = new[] { typeof(Application.DependencyInjection).Assembly, typeof(Infrastructure.DependencyInjection).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.GetInterfaces())
            .Where(i => i.IsGenericType && IsHandler(i.GetGenericTypeDefinition()))
            .Distinct();

        foreach (var handlerInterface in interfaces)
        {
            data.Add(handlerInterface);
        }

        return data;
    }

    // Building the real container catches a handler that was written but never registered, and checks
    // that validation wraps every handler, so no request can skip its validator.
    [Theory]
    [MemberData(nameof(HandlerInterfaces))]
    public void EveryHandler_ResolvesWrappedInItsValidationDecorator(Type handlerInterface)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:QuickBite"] = "Host=localhost;Database=unused" })
            .Build();

        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddApplication()
            .AddInfrastructure(configuration)
            .AddValidationDecorators()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService(handlerInterface);

        var expectedDecorator = handlerInterface.GetGenericTypeDefinition() == typeof(ICommandHandler<,>)
            ? typeof(ValidationCommandHandlerDecorator<,>)
            : typeof(ValidationQueryHandlerDecorator<,>);
        handler.GetType().GetGenericTypeDefinition().ShouldBe(expectedDecorator);
    }

    private static bool IsHandler(Type genericDefinition) =>
        genericDefinition == typeof(ICommandHandler<,>) || genericDefinition == typeof(IQueryHandler<,>);
}
