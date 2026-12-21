using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Application.Dishes;
using QuickBite.Application.Dishes.BrowseMenu;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Dishes;

internal sealed class BrowseMenuQueryHandler(QuickBiteDbContext db)
    : IQueryHandler<BrowseMenuQuery, PagedResult<DishDto>>
{
    public async Task<PagedResult<DishDto>> HandleAsync(BrowseMenuQuery query, CancellationToken cancellationToken)
    {
        // An unknown restaurant is a 404; a real restaurant with no matching dishes is an empty page.
        if (!await db.Restaurants.AnyAsync(r => r.Id == query.RestaurantId, cancellationToken))
        {
            throw NotFoundException.For<Restaurant>(query.RestaurantId);
        }

        var dishes = db.Dishes.AsNoTracking().Where(d => d.RestaurantId == query.RestaurantId);

        if (EnumNames.TryParse<DishCategory>(query.Category, out var category))
        {
            dishes = dishes.Where(d => d.Category == category);
        }

        if (query.MaxPrice is { } maxPrice)
        {
            dishes = dishes.Where(d => d.Price.Amount <= maxPrice);
        }

        if (query.AvailableOnly is true)
        {
            dishes = dishes.Where(d => d.IsAvailable);
        }

        if (query.VegetarianOnly is true)
        {
            dishes = dishes.Where(d => d.IsVegetarian);
        }

        var byPrice = Sort.Is(query.SortBy, MenuSortFields.Price);
        var ordered = (byPrice, Sort.ParseDirection(query.SortDirection)) switch
        {
            (true, SortDirection.Desc) => dishes.OrderByDescending(d => d.Price.Amount),
            (true, _) => dishes.OrderBy(d => d.Price.Amount),
            (false, SortDirection.Desc) => dishes.OrderByDescending(d => d.Name),
            (false, _) => dishes.OrderBy(d => d.Name),
        };

        return await ordered
            .ThenBy(d => d.Id)
            .Select(DishDto.Projection)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
