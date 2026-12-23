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

        // long, because a very large page number would overflow int and give PostgreSQL a negative offset.
        var offset = (long)(page - 1) * pageSize;

        IReadOnlyList<T> items = offset >= totalCount
            ? []
            : await query.Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }
}
