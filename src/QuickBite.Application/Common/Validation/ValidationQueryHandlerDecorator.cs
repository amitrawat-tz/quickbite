using FluentValidation;
using QuickBite.Application.Common.Messaging;

namespace QuickBite.Application.Common.Validation;

internal sealed class ValidationQueryHandlerDecorator<TQuery, TResult>(
    IQueryHandler<TQuery, TResult> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResult>
{
    public async Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken)
    {
        await RequestValidator.ValidateAsync(query, validators, cancellationToken);
        return await inner.HandleAsync(query, cancellationToken);
    }
}
