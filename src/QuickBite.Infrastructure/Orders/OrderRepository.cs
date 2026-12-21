using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Orders;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Orders;

internal sealed class OrderRepository(QuickBiteDbContext db) : IOrderRepository
{
    // Lines are auto-included (see OrderConfiguration), so the aggregate always loads whole.
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
