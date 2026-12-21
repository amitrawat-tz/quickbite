using QuickBite.Application.Common.Paging;

namespace QuickBite.Api.Restaurants;

public sealed record CreateRestaurantRequest(string? Name, string? City);

public sealed record SetRestaurantStatusRequest(bool? IsOpen);

public sealed class BrowseRestaurantsRequest
{
    public string? City { get; init; }

    public bool? IsOpen { get; init; }

    /// <summary>name or joinedAt (default name).</summary>
    public string? SortBy { get; init; }

    /// <summary>asc or desc (default asc).</summary>
    public string? SortDirection { get; init; }

    public int Page { get; init; } = PagingDefaults.Page;

    public int PageSize { get; init; } = PagingDefaults.PageSize;
}
