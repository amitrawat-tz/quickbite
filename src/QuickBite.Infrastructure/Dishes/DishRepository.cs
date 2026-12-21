using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Dishes;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Dishes;

internal sealed class DishRepository(QuickBiteDbContext db) : IDishRepository
{
    public Task<Dish?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Dishes.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await db.Dishes.Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken);

    public void Add(Dish dish) => db.Dishes.Add(dish);
}
