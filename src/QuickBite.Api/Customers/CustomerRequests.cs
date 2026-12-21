using QuickBite.Application.Common.Paging;

namespace QuickBite.Api.Customers;

/// <param name="FullName">Required, at most 100 characters.</param>
/// <param name="Email">Required, a valid address. Stored in lower case; must not belong to another customer.</param>
/// <param name="Phone">Required, exactly 10 digits.</param>
public sealed record SignUpCustomerRequest(string? FullName, string? Email, string? Phone);

public sealed class BrowseCustomersRequest
{
    /// <summary>Part of the full name, in any letter case.</summary>
    public string? Name { get; init; }

    /// <summary>A whole email address, in any letter case.</summary>
    public string? Email { get; init; }

    /// <summary>name or joinedAt (default name).</summary>
    public string? SortBy { get; init; }

    /// <summary>asc or desc (default asc).</summary>
    public string? SortDirection { get; init; }

    public int Page { get; init; } = PagingDefaults.Page;

    public int PageSize { get; init; } = PagingDefaults.PageSize;
}
