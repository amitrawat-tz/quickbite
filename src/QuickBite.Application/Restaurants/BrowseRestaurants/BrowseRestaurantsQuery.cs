using FluentValidation;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;

namespace QuickBite.Application.Restaurants.BrowseRestaurants;

public sealed record BrowseRestaurantsQuery(
    string? City = null,
    bool? IsOpen = null,
    string? SortBy = null,
    string? SortDirection = null,
    int Page = PagingDefaults.Page,
    int PageSize = PagingDefaults.PageSize) : IPagedQuery;

public static class RestaurantSortFields
{
    public const string Name = "name";
    public const string JoinedAt = "joinedAt";

    public static readonly IReadOnlyCollection<string> All = [Name, JoinedAt];
}

internal sealed class BrowseRestaurantsQueryValidator : PagedQueryValidator<BrowseRestaurantsQuery>
{
    public BrowseRestaurantsQueryValidator()
    {
        RuleFor(q => q.SortBy)
            .Must(value => Sort.IsValidField(value, RestaurantSortFields.All))
            .WithMessage($"sortBy must be one of: {string.Join(", ", RestaurantSortFields.All)}.");

        RuleFor(q => q.SortDirection)
            .Must(Sort.IsValidDirection)
            .WithMessage("sortDirection must be one of: asc, desc.");
    }
}
