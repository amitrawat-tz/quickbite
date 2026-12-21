using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes.BrowseMenu;

public sealed record BrowseMenuQuery(
    Guid RestaurantId,
    string? Category = null,
    decimal? MaxPrice = null,
    bool? AvailableOnly = null,
    bool? VegetarianOnly = null,
    string? SortBy = null,
    string? SortDirection = null,
    int Page = PagingDefaults.Page,
    int PageSize = PagingDefaults.PageSize) : IPagedQuery;

public static class MenuSortFields
{
    public const string Name = "name";
    public const string Price = "price";

    public static readonly IReadOnlyCollection<string> All = [Name, Price];
}

internal sealed class BrowseMenuQueryValidator : PagedQueryValidator<BrowseMenuQuery>
{
    public BrowseMenuQueryValidator()
    {
        RuleFor(q => q.Category)
            .Must(value => string.IsNullOrWhiteSpace(value) || EnumNames.IsValid<DishCategory>(value))
            .WithMessage(Dish.CategoryRuleMessage);

        RuleFor(q => q.MaxPrice)
            .GreaterThan(0m).WithMessage("maxPrice must be greater than 0.");

        RuleFor(q => q.SortBy)
            .Must(value => Sort.IsValidField(value, MenuSortFields.All))
            .WithMessage($"sortBy must be one of: {string.Join(", ", MenuSortFields.All)}.");

        RuleFor(q => q.SortDirection)
            .Must(Sort.IsValidDirection)
            .WithMessage("sortDirection must be one of: asc, desc.");
    }
}
