namespace QuickBite.Domain.Orders;

public interface IOrderRepository
{
    /// <summary>Loads the whole aggregate, lines included.</summary>
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    void Add(Order order);
}
