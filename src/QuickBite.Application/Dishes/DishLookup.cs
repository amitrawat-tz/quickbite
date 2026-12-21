using QuickBite.Application.Common.Exceptions;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

internal static class DishLookup
{
    /// <summary>
    /// Loads a dish through the restaurant in the route. A dish that exists under another restaurant is
    /// reported as not found, so one restaurant can never edit another's menu.
    /// </summary>
    public static async Task<Dish> GetForRestaurantAsync(
        this IDishRepository dishes, Guid restaurantId, Guid dishId, CancellationToken cancellationToken)
    {
        var dish = await dishes.GetByIdAsync(dishId, cancellationToken);

        return dish is not null && dish.BelongsTo(restaurantId)
            ? dish
            : throw NotFoundException.For<Dish>(dishId);
    }
}
