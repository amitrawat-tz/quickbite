namespace QuickBite.Infrastructure.Persistence;

/// <summary>
/// Escapes user input for LIKE and ILIKE, so characters such as % and _ match themselves instead of acting as wildcards.
/// </summary>
internal static class LikePattern
{
    public const string EscapeCharacter = "\\";

    public static string Escape(string value) =>
        value
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter, StringComparison.Ordinal)
            .Replace("%", EscapeCharacter + "%", StringComparison.Ordinal)
            .Replace("_", EscapeCharacter + "_", StringComparison.Ordinal);
}
