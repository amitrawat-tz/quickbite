namespace QuickBite.Domain.Orders;

/// <summary>A requested dish that blocks the order, and why. The name is null when the dish does not exist.</summary>
public sealed record UnorderableDish(Guid DishId, string? DishName, UnorderableReason Reason);
