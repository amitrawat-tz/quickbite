using FluentValidation;

namespace QuickBite.Application.Common.Paging;

/// <summary>
/// Paging rules shared by every list query. Query validators inherit from this and add their own rules.
/// </summary>
public abstract class PagedQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : IPagedQuery
{
    protected PagedQueryValidator()
    {
        RuleFor(q => q.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("page must be at least 1.");

        RuleFor(q => q.PageSize)
            .InclusiveBetween(1, PagingDefaults.MaxPageSize)
            .WithMessage($"pageSize must be between 1 and {PagingDefaults.MaxPageSize}.");
    }
}
