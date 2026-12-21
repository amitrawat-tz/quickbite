using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Common.Paging;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders.GetCustomerOrders;

public sealed record GetCustomerOrdersQuery(
    Guid CustomerId,
    string? Status = null,
    int Page = PagingDefaults.Page,
    int PageSize = PagingDefaults.PageSize) : IPagedQuery;

internal sealed class GetCustomerOrdersQueryValidator : PagedQueryValidator<GetCustomerOrdersQuery>
{
    public GetCustomerOrdersQueryValidator()
    {
        RuleFor(q => q.Status)
            .Must(value => string.IsNullOrWhiteSpace(value) || EnumNames.IsValid<OrderStatus>(value))
            .WithMessage(EnumNames.OneOfMessage<OrderStatus>("Status"));
    }
}
