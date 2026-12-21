using FluentValidation;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers.BrowseCustomers;

/// <param name="Name">Part of the full name, in any letter case.</param>
/// <param name="Email">A whole email address, in any letter case.</param>
public sealed record BrowseCustomersQuery(
    string? Name = null,
    string? Email = null,
    string? SortBy = null,
    string? SortDirection = null,
    int Page = PagingDefaults.Page,
    int PageSize = PagingDefaults.PageSize) : IPagedQuery;

public static class CustomerSortFields
{
    public const string Name = "name";
    public const string JoinedAt = "joinedAt";

    public static readonly IReadOnlyCollection<string> All = [Name, JoinedAt];
}

internal sealed class BrowseCustomersQueryValidator : PagedQueryValidator<BrowseCustomersQuery>
{
    public BrowseCustomersQueryValidator()
    {
        RuleFor(q => q.Name)
            .MaximumLength(Customer.FullNameMaxLength)
            .WithMessage($"name must be at most {Customer.FullNameMaxLength} characters.");

        RuleFor(q => q.Email)
            .Must(value => string.IsNullOrWhiteSpace(value) || Domain.Customers.Email.IsValid(value))
            .WithMessage(Domain.Customers.Email.FormatMessage);

        RuleFor(q => q.SortBy)
            .Must(value => Sort.IsValidField(value, CustomerSortFields.All))
            .WithMessage($"sortBy must be one of: {string.Join(", ", CustomerSortFields.All)}.");

        RuleFor(q => q.SortDirection)
            .Must(Sort.IsValidDirection)
            .WithMessage("sortDirection must be one of: asc, desc.");
    }
}
