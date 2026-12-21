using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Application.Restaurants;
using QuickBite.Application.Restaurants.BrowseRestaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Restaurants;

internal sealed class BrowseRestaurantsQueryHandler(QuickBiteDbContext db)
    : IQueryHandler<BrowseRestaurantsQuery, PagedResult<RestaurantDto>>
{
    public Task<PagedResult<RestaurantDto>> HandleAsync(BrowseRestaurantsQuery query, CancellationToken cancellationToken)
    {
        var restaurants = db.Restaurants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            // ILIKE without wildcards is a case-insensitive equality check done by PostgreSQL.
            var city = LikePattern.Escape(query.City.Trim());
            restaurants = restaurants.Where(r => EF.Functions.ILike(r.City, city, LikePattern.EscapeCharacter));
        }

        if (query.IsOpen is { } isOpen)
        {
            restaurants = restaurants.Where(r => r.IsOpen == isOpen);
        }

        var byJoinedAt = Sort.Is(query.SortBy, RestaurantSortFields.JoinedAt);
        var ordered = (byJoinedAt, Sort.ParseDirection(query.SortDirection)) switch
        {
            (true, SortDirection.Desc) => restaurants.OrderByDescending(r => r.JoinedAt),
            (true, _) => restaurants.OrderBy(r => r.JoinedAt),
            (false, SortDirection.Desc) => restaurants.OrderByDescending(r => r.Name),
            (false, _) => restaurants.OrderBy(r => r.Name),
        };

        return ordered
            .ThenBy(r => r.Id)
            .Select(RestaurantDto.Projection)
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
