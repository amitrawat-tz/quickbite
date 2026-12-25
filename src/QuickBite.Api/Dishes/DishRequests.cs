using QuickBite.Application.Common.Paging;

namespace QuickBite.Api.Dishes;

/// <param name="Name">Required, at most 100 characters.</param>
/// <param name="Price">In rupees: greater than 0 and at most 10000. Rounded to two decimals.</param>
/// <param name="Category">Starter, MainCourse, Dessert or Beverage.</param>
/// <param name="Description">Optional, at most 500 characters.</param>
/// <param name="IsVegetarian">Optional. Left out: not vegetarian when adding, unchanged when editing.</param>
// The defaults are what mark the last two fields as optional in the OpenAPI document.
public sealed record DishRequest(
    string? Name,
    decimal? Price,
    string? Category,
    string? Description = null,
    bool? IsVegetarian = null);

public sealed record SetDishAvailabilityRequest(bool? IsAvailable);

public sealed class BrowseMenuRequest
{
    /// <summary>Starter, MainCourse, Dessert or Beverage.</summary>
    public string? Category { get; init; }

    /// <summary>Inclusive: a dish priced exactly at maxPrice is included.</summary>
    public decimal? MaxPrice { get; init; }

    public bool? AvailableOnly { get; init; }

    public bool? VegetarianOnly { get; init; }

    /// <summary>name or price (default name).</summary>
    public string? SortBy { get; init; }

    /// <summary>asc or desc (default asc).</summary>
    public string? SortDirection { get; init; }

    public int Page { get; init; } = PagingDefaults.Page;

    public int PageSize { get; init; } = PagingDefaults.PageSize;
}
