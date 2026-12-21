using FluentValidation;
using QuickBite.Application.Common.Messaging;

namespace QuickBite.Application.Common.Validation;

internal sealed class ValidationCommandHandlerDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
{
    public async Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        await RequestValidator.ValidateAsync(command, validators, cancellationToken);
        return await inner.HandleAsync(command, cancellationToken);
    }
}
