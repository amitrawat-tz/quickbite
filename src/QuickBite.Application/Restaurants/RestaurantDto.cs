using System.Linq.Expressions;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

public sealed record RestaurantDto(Guid Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt)
{
    /// <summary>Projection for queries, so EF Core selects only the columns the DTO needs.</summary>
    public static readonly Expression<Func<Restaurant, RestaurantDto>> Projection =
        r => new RestaurantDto(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt);

    public static RestaurantDto From(Restaurant restaurant) =>
        new(restaurant.Id, restaurant.Name, restaurant.City, restaurant.IsOpen, restaurant.JoinedAt);
}

public sealed record RestaurantDetailsDto(
    Guid Id,
    string Name,
    string City,
    bool IsOpen,
    DateTimeOffset JoinedAt,
    int AvailableDishCount);
