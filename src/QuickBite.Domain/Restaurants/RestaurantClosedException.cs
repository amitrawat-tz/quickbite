using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

public sealed class RestaurantClosedException(Guid restaurantId, string restaurantName)
    : BusinessRuleViolationException($"Restaurant '{restaurantName}' is closed and is not accepting orders.")
{
    public Guid RestaurantId { get; } = restaurantId;

    public override string Title => "The restaurant is closed.";

    public override IReadOnlyDictionary<string, object?> Extensions =>
        new Dictionary<string, object?> { ["restaurantId"] = RestaurantId };
}
