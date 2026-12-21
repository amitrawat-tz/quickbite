namespace QuickBite.Application.Common.Messaging;

/// <summary>
/// Handles one read-only use case. Implementations live in Infrastructure and project straight to DTOs.
/// </summary>
public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
