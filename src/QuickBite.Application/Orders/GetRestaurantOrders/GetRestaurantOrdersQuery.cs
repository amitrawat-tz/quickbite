using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders.GetRestaurantOrders;

/// <param name="SortDirection">
/// By time placed: desc (default) for newest first, asc for oldest first, as a kitchen works through Placed orders.
/// </param>
public sealed record GetRestaurantOrdersQuery(
    Guid RestaurantId,
    string? Status = null,
    string? SortDirection = null,
    int Page = PagingDefaults.Page,
    int PageSize = PagingDefaults.PageSize) : IPagedQuery;

internal sealed class GetRestaurantOrdersQueryValidator : PagedQueryValidator<GetRestaurantOrdersQuery>
{
    public GetRestaurantOrdersQueryValidator()
    {
        RuleFor(q => q.Status)
            .Must(value => string.IsNullOrWhiteSpace(value) || EnumNames.IsValid<OrderStatus>(value))
            .WithMessage(EnumNames.OneOfMessage<OrderStatus>("Status"));

        RuleFor(q => q.SortDirection)
            .Must(Sort.IsValidDirection)
            .WithMessage("sortDirection must be one of: asc, desc.");
    }
}
