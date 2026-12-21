namespace QuickBite.Domain.Dishes;

public interface IDishRepository
{
    Task<Dish?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loads several dishes in one query. Ids that do not exist are simply missing from the result.</summary>
    Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    void Add(Dish dish);
}
