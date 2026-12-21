using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Exceptions;
using QuickBite.Domain.Orders;
using QuickBite.IntegrationTests.Support;

namespace QuickBite.IntegrationTests.Orders;

/// <summary>
/// The manager advances an order while the customer cancels it. Both requests read the order as Placed, so
/// both domain checks pass; the xmin concurrency token makes the second save fail instead of overwriting.
/// </summary>
public class OrderConcurrencyTests(ApiFixture fixture) : OrderTest(fixture)
{
    [Fact]
    public async Task SecondChangeToTheSameOrder_IsRejected()
    {
        var placed = await PlaceOrderAsync((PaneerTikka.Id, 1));
        var now = QuickBiteApiFactory.StartTime.AddMinutes(1);

        await using var manager = Fixture.CreateDbContext();
        await using var customer = Fixture.CreateDbContext();
        var managersCopy = await manager.Orders.SingleAsync(o => o.Id == placed.Id, Ct);
        var customersCopy = await customer.Orders.SingleAsync(o => o.Id == placed.Id, Ct);

        managersCopy.AdvanceTo(OrderStatus.Preparing, now);
        customersCopy.Cancel("Ordered by mistake", now);
        await manager.SaveChangesAsync(Ct);

        var ex = await Should.ThrowAsync<ConcurrencyConflictException>(() => customer.SaveChangesAsync(Ct));

        ex.InnerException.ShouldBeOfType<DbUpdateConcurrencyException>();
        (await GetOrderAsync(placed.Id)).Status.ShouldBe(OrderStatus.Preparing);
    }

    [Fact]
    public async Task LoadingAnOrder_AlwaysBringsItsLines()
    {
        var placed = await PlaceOrderAsync((PaneerTikka.Id, 1), (VegBiryani.Id, 2));

        await using var db = Fixture.CreateDbContext();
        var order = await db.Orders.SingleAsync(o => o.Id == placed.Id, Ct);

        order.Lines.Select(l => (l.DishName, l.Quantity)).OrderBy(l => l.DishName)
            .ShouldBe([("Paneer Tikka", 1), ("Veg Biryani", 2)]);
    }
}
