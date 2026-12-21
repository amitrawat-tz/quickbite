namespace QuickBite.Application.Dishes.GetDish;

public sealed record GetDishQuery(Guid RestaurantId, Guid DishId);
