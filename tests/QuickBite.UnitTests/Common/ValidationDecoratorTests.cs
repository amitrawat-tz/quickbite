using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using QuickBite.Application;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Validation;

namespace QuickBite.UnitTests.Common;

public class ValidationDecoratorTests
{
    public sealed record Ping(string Name);

    private static InlineValidator<Ping> NameRequired()
    {
        var validator = new InlineValidator<Ping>();
        validator.RuleFor(p => p.Name).NotEmpty().WithMessage("Name is required.");
        return validator;
    }

    private static InlineValidator<Ping> NameShort()
    {
        var validator = new InlineValidator<Ping>();
        validator.RuleFor(p => p.Name).MaximumLength(3).WithMessage("Name is too long.");
        return validator;
    }

    [Fact]
    public async Task Command_ValidRequest_CallsInnerHandler()
    {
        var inner = Substitute.For<ICommandHandler<Ping, string>>();
        inner.HandleAsync(Arg.Any<Ping>(), Arg.Any<CancellationToken>()).Returns("pong");
        var decorator = new ValidationCommandHandlerDecorator<Ping, string>(inner, [NameRequired()]);

        var result = await decorator.HandleAsync(new Ping("abc"), TestContext.Current.CancellationToken);

        result.ShouldBe("pong");
    }

    [Fact]
    public async Task Command_NoValidators_CallsInnerHandler()
    {
        var inner = Substitute.For<ICommandHandler<Ping, string>>();
        inner.HandleAsync(Arg.Any<Ping>(), Arg.Any<CancellationToken>()).Returns("pong");
        var decorator = new ValidationCommandHandlerDecorator<Ping, string>(inner, []);

        (await decorator.HandleAsync(new Ping(""), TestContext.Current.CancellationToken)).ShouldBe("pong");
    }

    [Fact]
    public async Task Command_InvalidRequest_ThrowsWithEveryFailureAndSkipsHandler()
    {
        var inner = Substitute.For<ICommandHandler<Ping, string>>();
        var decorator = new ValidationCommandHandlerDecorator<Ping, string>(inner, [NameRequired(), NameShort()]);

        var ex = await Should.ThrowAsync<ValidationException>(
            () => decorator.HandleAsync(new Ping("    "), TestContext.Current.CancellationToken));

        ex.Errors.Select(e => e.ErrorMessage).ShouldBe(["Name is required.", "Name is too long."]);
        await inner.DidNotReceive().HandleAsync(Arg.Any<Ping>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Query_ValidRequest_CallsInnerHandler()
    {
        var inner = Substitute.For<IQueryHandler<Ping, string>>();
        inner.HandleAsync(Arg.Any<Ping>(), Arg.Any<CancellationToken>()).Returns("pong");
        var decorator = new ValidationQueryHandlerDecorator<Ping, string>(inner, [NameRequired()]);

        (await decorator.HandleAsync(new Ping("abc"), TestContext.Current.CancellationToken)).ShouldBe("pong");
    }

    [Fact]
    public async Task Query_InvalidRequest_ThrowsAndSkipsHandler()
    {
        var inner = Substitute.For<IQueryHandler<Ping, string>>();
        var decorator = new ValidationQueryHandlerDecorator<Ping, string>(inner, [NameRequired()]);

        await Should.ThrowAsync<ValidationException>(() => decorator.HandleAsync(new Ping(""), TestContext.Current.CancellationToken));
        await inner.DidNotReceive().HandleAsync(Arg.Any<Ping>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void AddValidationDecorators_WrapsRegisteredHandlers()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddScoped(_ => Substitute.For<ICommandHandler<Ping, string>>());
        services.AddScoped(_ => Substitute.For<IQueryHandler<Ping, string>>());

        services.AddValidationDecorators();

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<ICommandHandler<Ping, string>>()
            .ShouldBeOfType<ValidationCommandHandlerDecorator<Ping, string>>();
        provider.GetRequiredService<IQueryHandler<Ping, string>>()
            .ShouldBeOfType<ValidationQueryHandlerDecorator<Ping, string>>();
    }
}
