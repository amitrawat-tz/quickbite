using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common.Paging;

namespace QuickBite.Infrastructure.Persistence;

public static class QueryableExtensions
{
    /// <summary>
    /// Runs a count and a skip/take over an already ordered query. Every list endpoint pages through this.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }
}
