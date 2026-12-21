using System.Text.RegularExpressions;
using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

/// <summary>
/// An email address, trimmed and stored in lower case so uniqueness ignores letter case.
/// </summary>
public sealed partial record Email
{
    public const int MaxLength = 254;
    public const string FormatMessage = "Email must be a valid email address.";

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Email Create(string? value)
    {
        if (!IsValid(value))
        {
            throw new DomainValidationException(nameof(Email), FormatMessage);
        }

        return new Email(value!.Trim().ToLowerInvariant());
    }

    /// <summary>
    /// A practical check, not full RFC 5322: one @, something before it, a domain with a dot, no spaces.
    /// </summary>
    public static bool IsValid(string? value)
    {
        var candidate = value?.Trim();
        return candidate is { Length: > 0 and <= MaxLength } && Format().IsMatch(candidate);
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex Format();
}
