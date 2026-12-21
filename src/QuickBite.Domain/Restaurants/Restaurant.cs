using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

public sealed class Restaurant : Entity
{
    public const int NameMaxLength = 100;
    public const int CityMaxLength = 100;

    private Restaurant()
    {
    }

    public string Name { get; private set; } = null!;

    public string City { get; private set; } = null!;

    public bool IsOpen { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>
    /// Onboards a restaurant. New restaurants start closed so they take no orders until the manager is ready.
    /// </summary>
    public static Restaurant Create(string? name, string? city, DateTimeOffset joinedAt) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = Guard.Required(name, nameof(Name), NameMaxLength),
        City = Guard.Required(city, nameof(City), CityMaxLength),
        IsOpen = false,
        JoinedAt = joinedAt,
    };

    public void Open() => IsOpen = true;

    public void Close() => IsOpen = false;

    public void EnsureAcceptingOrders()
    {
        if (!IsOpen)
        {
            throw new RestaurantClosedException(Id, Name);
        }
    }
}
