using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Domain.Orders;

/// <summary>
/// A dish as it was when the order was placed. Name and price are copies, so later menu edits never
/// change what the customer was charged.
/// </summary>
public sealed class OrderLine
{
    private OrderLine()
    {
    }

    public Guid DishId { get; private set; }

    public string DishName { get; private set; } = null!;

    public Money UnitPrice { get; private set; } = null!;

    public int Quantity { get; private set; }

    public Money LineTotal { get; private set; } = null!;

    internal static OrderLine From(Dish dish, int quantity) => new()
    {
        DishId = dish.Id,
        DishName = dish.Name,
        UnitPrice = dish.Price,
        Quantity = quantity,
        LineTotal = dish.Price * quantity,
    };
}
