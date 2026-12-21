namespace QuickBite.Application.Common.Persistence;

/// <summary>
/// Commits everything a command changed in one transaction. Repositories only track changes;
/// nothing reaches the database until a handler calls this.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
