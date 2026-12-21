using System.Text.RegularExpressions;
using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

/// <summary>An Indian mobile number: exactly 10 digits, without +91, spaces or dashes.</summary>
public sealed partial record PhoneNumber
{
    public const int Length = 10;
    public const string FormatMessage = "Phone must be exactly 10 digits.";

    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public static PhoneNumber Create(string? value)
    {
        if (!IsValid(value))
        {
            throw new DomainValidationException("Phone", FormatMessage);
        }

        return new PhoneNumber(value!.Trim());
    }

    // [0-9] rather than \d, which would also accept digits from other scripts.
    public static bool IsValid(string? value) => value is not null && Format().IsMatch(value.Trim());

    public override string ToString() => Value;

    [GeneratedRegex("^[0-9]{10}$")]
    private static partial Regex Format();
}
