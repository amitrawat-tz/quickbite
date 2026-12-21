namespace QuickBite.Domain.Orders;

/// <summary>One requested dish and how many of it, before any checks.</summary>
public readonly record struct OrderItem(Guid DishId, int Quantity);
