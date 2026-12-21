using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Dishes;
using QuickBite.Application.Dishes.GetDish;
using QuickBite.Domain.Dishes;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Dishes;

internal sealed class GetDishQueryHandler(QuickBiteDbContext db) : IQueryHandler<GetDishQuery, DishDto>
{
    public async Task<DishDto> HandleAsync(GetDishQuery query, CancellationToken cancellationToken) =>
        await db.Dishes
            .AsNoTracking()
            .Where(d => d.Id == query.DishId && d.RestaurantId == query.RestaurantId)
            .Select(DishDto.Projection)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw NotFoundException.For<Dish>(query.DishId);
}
