using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Orders;
using QuickBite.Application.Orders.GetCustomerOrders;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Orders;

internal sealed class GetCustomerOrdersQueryHandler(QuickBiteDbContext db)
    : IQueryHandler<GetCustomerOrdersQuery, PagedResult<OrderSummaryDto>>
{
    public async Task<PagedResult<OrderSummaryDto>> HandleAsync(GetCustomerOrdersQuery query, CancellationToken cancellationToken)
    {
        // An unknown customer is a 404; a customer who has not ordered yet gets an empty page.
        if (!await db.Customers.AnyAsync(c => c.Id == query.CustomerId, cancellationToken))
        {
            throw NotFoundException.For<Customer>(query.CustomerId);
        }

        var orders = db.Orders.AsNoTracking().Where(o => o.CustomerId == query.CustomerId);

        if (EnumNames.TryParse<OrderStatus>(query.Status, out var status))
        {
            orders = orders.Where(o => o.Status == status);
        }

        var summaries =
            from o in orders
            join r in db.Restaurants on o.RestaurantId equals r.Id
            orderby o.PlacedAt descending, o.Id descending
            select new OrderSummaryDto(o.Id, o.RestaurantId, r.Name, o.Lines.Count, o.Total.Amount, o.Status, o.PlacedAt);

        return await summaries.ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
