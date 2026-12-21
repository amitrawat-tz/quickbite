using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Orders;
using QuickBite.Application.Orders.GetOrderDetails;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Orders;

/// <summary>
/// One SQL statement: the order joined to its restaurant and customer for their names, with the lines
/// fetched through a left join in the same query.
/// </summary>
internal sealed class GetOrderDetailsQueryHandler(QuickBiteDbContext db) : IQueryHandler<GetOrderDetailsQuery, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> HandleAsync(GetOrderDetailsQuery query, CancellationToken cancellationToken)
    {
        var details =
            from o in db.Orders.AsNoTracking()
            where o.Id == query.OrderId
            join r in db.Restaurants on o.RestaurantId equals r.Id
            join c in db.Customers on o.CustomerId equals c.Id
            select new OrderDetailsDto(
                o.Id,
                o.Status,
                o.RestaurantId,
                r.Name,
                o.CustomerId,
                c.FullName,
                o.PlacedAt,
                o.StatusChangedAt,
                o.Lines
                    .OrderBy(l => l.DishName)
                    .Select(l => new OrderLineDto(l.DishId, l.DishName, l.UnitPrice.Amount, l.Quantity, l.LineTotal.Amount))
                    .ToList(),
                o.Subtotal.Amount,
                o.DeliveryFee.Amount,
                o.Total.Amount,
                o.CancellationReason,
                o.CancelledAt);

        return await details.FirstOrDefaultAsync(cancellationToken)
            ?? throw NotFoundException.For<Order>(query.OrderId);
    }
}
