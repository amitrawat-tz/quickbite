namespace QuickBite.Application.Common.Paging;

public interface IPagedQuery
{
    int Page { get; }

    int PageSize { get; }
}

public static class PagingDefaults
{
    public const int Page = 1;
    public const int PageSize = 20;
    public const int MaxPageSize = 100;
}
