using QuickBite.Domain.Common;

namespace QuickBite.Domain.Dishes;

/// <summary>
/// A dish on one restaurant's menu. Dishes are never deleted: taking one off sale keeps past orders intact.
/// </summary>
public sealed class Dish : Entity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const decimal MaxPrice = 10_000m;

    public static readonly string PriceRuleMessage = $"Price must be greater than 0 and at most {MaxPrice:0}.";
    public static readonly string CategoryRuleMessage =
        $"Category must be one of: {string.Join(", ", Enum.GetNames<DishCategory>())}.";

    private Dish()
    {
    }

    public Guid RestaurantId { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public Money Price { get; private set; } = null!;

    public DishCategory Category { get; private set; }

    public bool IsAvailable { get; private set; }

    public bool IsVegetarian { get; private set; }

    public static Dish Create(
        Guid restaurantId,
        string? name,
        string? description,
        decimal price,
        DishCategory category,
        bool isVegetarian)
    {
        var dish = new Dish
        {
            Id = Guid.CreateVersion7(),
            RestaurantId = restaurantId,
            IsAvailable = true,
        };

        dish.UpdateDetails(name, description, price, category, isVegetarian);
        return dish;
    }

    /// <summary>
    /// Limits apply to the price after rounding to two decimals, so 0.004 is rejected and 10000.004 is accepted.
    /// </summary>
    public static bool IsValidPrice(decimal price)
    {
        var rounded = decimal.Round(price, 2, MidpointRounding.AwayFromZero);
        return rounded > 0 && rounded <= MaxPrice;
    }

    /// <summary>Replaces all editable details. Orders placed earlier keep their own copy of name and price.</summary>
    public void UpdateDetails(string? name, string? description, decimal price, DishCategory category, bool isVegetarian)
    {
        // Everything is checked before anything is assigned, so a rejected edit leaves the dish as it was.
        var validName = Guard.Required(name, nameof(Name), NameMaxLength);
        var validDescription = Guard.Optional(description, nameof(Description), DescriptionMaxLength);

        if (!IsValidPrice(price))
        {
            throw new DomainValidationException(nameof(Price), PriceRuleMessage);
        }

        if (!Enum.IsDefined(category))
        {
            throw new DomainValidationException(nameof(Category), CategoryRuleMessage);
        }

        Name = validName;
        Description = validDescription;
        Price = Money.Of(price);
        Category = category;
        IsVegetarian = isVegetarian;
    }

    public void MarkAvailable() => IsAvailable = true;

    public void MarkUnavailable() => IsAvailable = false;

    public bool BelongsTo(Guid restaurantId) => RestaurantId == restaurantId;
}
