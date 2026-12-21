using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Restaurants;

internal sealed class RestaurantRepository(QuickBiteDbContext db) : IRestaurantRepository
{
    public Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Restaurants.AnyAsync(r => r.Id == id, cancellationToken);

    public void Add(Restaurant restaurant) => db.Restaurants.Add(restaurant);
}
