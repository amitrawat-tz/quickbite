using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Application.Orders;
using QuickBite.Application.Orders.GetRestaurantOrders;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Orders;

internal sealed class GetRestaurantOrdersQueryHandler(QuickBiteDbContext db)
    : IQueryHandler<GetRestaurantOrdersQuery, PagedResult<RestaurantOrderSummaryDto>>
{
    public async Task<PagedResult<RestaurantOrderSummaryDto>> HandleAsync(
        GetRestaurantOrdersQuery query,
        CancellationToken cancellationToken)
    {
        // An unknown restaurant is a 404; a restaurant that has had no orders gets an empty page.
        if (!await db.Restaurants.AnyAsync(r => r.Id == query.RestaurantId, cancellationToken))
        {
            throw NotFoundException.For<Restaurant>(query.RestaurantId);
        }

        var orders = db.Orders.AsNoTracking().Where(o => o.RestaurantId == query.RestaurantId);

        if (EnumNames.TryParse<OrderStatus>(query.Status, out var status))
        {
            orders = orders.Where(o => o.Status == status);
        }

        // Newest first unless asked otherwise; the id tie-break keeps pages from overlapping.
        orders = Sort.Is(query.SortDirection, "asc")
            ? orders.OrderBy(o => o.PlacedAt).ThenBy(o => o.Id)
            : orders.OrderByDescending(o => o.PlacedAt).ThenByDescending(o => o.Id);

        var summaries =
            from o in orders
            join c in db.Customers on o.CustomerId equals c.Id
            select new RestaurantOrderSummaryDto(
                o.Id, o.CustomerId, c.FullName, o.Lines.Count, o.Total.Amount, o.Status, o.PlacedAt, o.StatusChangedAt);

        return await summaries.ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
