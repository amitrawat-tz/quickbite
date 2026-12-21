using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Messaging;
using QuickBite.Application.Common.Paging;
using QuickBite.Application.Common.Sorting;
using QuickBite.Application.Customers;
using QuickBite.Application.Customers.BrowseCustomers;
using QuickBite.Domain.Customers;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Customers;

internal sealed class BrowseCustomersQueryHandler(QuickBiteDbContext db)
    : IQueryHandler<BrowseCustomersQuery, PagedResult<CustomerDto>>
{
    public async Task<PagedResult<CustomerDto>> HandleAsync(BrowseCustomersQuery query, CancellationToken cancellationToken)
    {
        var customers = db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            var pattern = $"%{LikePattern.Escape(query.Name.Trim())}%";
            customers = customers.Where(c => EF.Functions.ILike(c.FullName, pattern, LikePattern.EscapeCharacter));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            // Stored emails are lower case, so normalising the filter the same way makes this an index lookup.
            var email = Email.Create(query.Email);
            customers = customers.Where(c => c.Email == email);
        }

        var byJoinedAt = Sort.Is(query.SortBy, CustomerSortFields.JoinedAt);
        var ordered = (byJoinedAt, Sort.ParseDirection(query.SortDirection)) switch
        {
            (true, SortDirection.Desc) => customers.OrderByDescending(c => c.JoinedAt),
            (true, _) => customers.OrderBy(c => c.JoinedAt),
            (false, SortDirection.Desc) => customers.OrderByDescending(c => c.FullName),
            (false, _) => customers.OrderBy(c => c.FullName),
        };

        // Email and phone are value-converted, so EF Core cannot read their Value inside a SQL projection
        // (see GetCustomerQueryHandler). One page of untracked rows is mapped in memory instead.
        var page = await ordered.ThenBy(c => c.Id).ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        return new PagedResult<CustomerDto>([.. page.Items.Select(CustomerDto.From)], page.Page, page.PageSize, page.TotalCount);
    }
}
