namespace QuickBite.Application.Common.Messaging;

/// <summary>
/// Handles one use case that changes state. Each command has exactly one handler.
/// </summary>
public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
