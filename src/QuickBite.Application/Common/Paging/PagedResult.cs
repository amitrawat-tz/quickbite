namespace QuickBite.Application.Common.Paging;

/// <summary>
/// One page of a list plus what a client needs to page through the rest.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
