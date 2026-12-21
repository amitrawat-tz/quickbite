using System.Linq.Expressions;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

public sealed record DishDto(
    Guid Id,
    Guid RestaurantId,
    string Name,
    string? Description,
    decimal Price,
    DishCategory Category,
    bool IsAvailable,
    bool IsVegetarian)
{
    public static readonly Expression<Func<Dish, DishDto>> Projection =
        d => new DishDto(d.Id, d.RestaurantId, d.Name, d.Description, d.Price.Amount, d.Category, d.IsAvailable, d.IsVegetarian);

    public static DishDto From(Dish dish) =>
        new(dish.Id, dish.RestaurantId, dish.Name, dish.Description, dish.Price.Amount, dish.Category, dish.IsAvailable, dish.IsVegetarian);
}
