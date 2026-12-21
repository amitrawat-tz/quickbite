using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Validation;
using QuickBite.Application.Orders;

namespace QuickBite.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)), publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        // Bad fee settings stop the app at startup instead of failing the first order.
        services.AddOptions<DeliveryFeeOptions>()
            .BindConfiguration(DeliveryFeeOptions.SectionName)
            .Validate(options => options.IsValid(), "DeliveryFee:Fee and DeliveryFee:FreeDeliveryThreshold must not be negative.")
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Wraps every registered command and query handler so its validators run first. Call this after
    /// every layer has registered its handlers (query handlers live in Infrastructure).
    /// </summary>
    public static IServiceCollection AddValidationDecorators(this IServiceCollection services)
    {
        services.TryDecorate(typeof(ICommandHandler<,>), typeof(ValidationCommandHandlerDecorator<,>));
        services.TryDecorate(typeof(IQueryHandler<,>), typeof(ValidationQueryHandlerDecorator<,>));

        return services;
    }
}
