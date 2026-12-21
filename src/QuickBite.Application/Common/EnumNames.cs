namespace QuickBite.Application.Common;

/// <summary>
/// Enum values (dish category, order status) arrive as text, so an unknown value gets a normal validation
/// error instead of a JSON error. Only names are accepted, in any letter case; numbers such as "1" are not.
/// </summary>
public static class EnumNames
{
    public static bool TryParse<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        var name = Enum.GetNames<TEnum>()
            .FirstOrDefault(n => string.Equals(n, value?.Trim(), StringComparison.OrdinalIgnoreCase));

        result = name is null ? default : Enum.Parse<TEnum>(name);
        return name is not null;
    }

    public static bool IsValid<TEnum>(string? value)
        where TEnum : struct, Enum => TryParse<TEnum>(value, out _);

    /// <summary>For values a validator has already accepted.</summary>
    public static TEnum Parse<TEnum>(string? value)
        where TEnum : struct, Enum =>
        TryParse<TEnum>(value, out var result)
            ? result
            : throw new ArgumentException($"'{value}' is not a valid {typeof(TEnum).Name}.", nameof(value));

    public static string OneOfMessage<TEnum>(string field)
        where TEnum : struct, Enum => $"{field} must be one of: {string.Join(", ", Enum.GetNames<TEnum>())}.";
}
