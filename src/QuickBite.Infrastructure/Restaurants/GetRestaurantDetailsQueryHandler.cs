using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Restaurants;
using QuickBite.Application.Restaurants.GetRestaurantDetails;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Restaurants;

internal sealed class GetRestaurantDetailsQueryHandler(QuickBiteDbContext db)
    : IQueryHandler<GetRestaurantDetailsQuery, RestaurantDetailsDto>
{
    // One round trip: the dish count is a correlated subquery inside the restaurant select.
    public async Task<RestaurantDetailsDto> HandleAsync(GetRestaurantDetailsQuery query, CancellationToken cancellationToken) =>
        await db.Restaurants
            .AsNoTracking()
            .Where(r => r.Id == query.RestaurantId)
            .Select(r => new RestaurantDetailsDto(
                r.Id,
                r.Name,
                r.City,
                r.IsOpen,
                r.JoinedAt,
                db.Dishes.Count(d => d.RestaurantId == r.Id && d.IsAvailable)))
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw NotFoundException.For<Restaurant>(query.RestaurantId);
}
