namespace QuickBite.Application.Common.Sorting;

public enum SortDirection
{
    Asc,
    Desc,
}

/// <summary>
/// Sort parameters arrive as free text from the query string. Validators use the IsValid* checks to reject
/// unknown values with a clear message; handlers then parse values they already know are valid.
/// </summary>
public static class Sort
{
    public static readonly IReadOnlyCollection<string> Directions = ["asc", "desc"];

    public static bool IsValidField(string? value, IReadOnlyCollection<string> allowed) =>
        string.IsNullOrWhiteSpace(value) || allowed.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool IsValidDirection(string? value) => IsValidField(value, Directions);

    public static SortDirection ParseDirection(string? value) =>
        Is(value, "desc") ? SortDirection.Desc : SortDirection.Asc;

    public static bool Is(string? value, string field) =>
        string.Equals(value?.Trim(), field, StringComparison.OrdinalIgnoreCase);
}
