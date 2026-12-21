using System.Globalization;

namespace QuickBite.Domain.Common;

/// <summary>
/// An amount in Indian rupees, always held with exactly two decimal places and never negative.
/// </summary>
public sealed record Money : IComparable<Money>
{
    public static readonly Money Zero = Of(0m);

    private Money(decimal amount) => Amount = amount;

    public decimal Amount { get; }

    public static Money Of(decimal amount)
    {
        // Adding 0.00m fixes the scale at two, so 100 is stored and serialized as 100.00.
        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero) + 0.00m;

        if (rounded < 0)
        {
            throw new DomainValidationException("Amount", "An amount of money cannot be negative.");
        }

        return new Money(rounded);
    }

    public static Money operator +(Money left, Money right) => Of(left.Amount + right.Amount);

    public static Money operator *(Money money, int quantity) => Of(money.Amount * quantity);

    public static bool operator <(Money left, Money right) => left.Amount < right.Amount;

    public static bool operator >(Money left, Money right) => left.Amount > right.Amount;

    public static bool operator <=(Money left, Money right) => left.Amount <= right.Amount;

    public static bool operator >=(Money left, Money right) => left.Amount >= right.Amount;

    public int CompareTo(Money? other) => other is null ? 1 : Amount.CompareTo(other.Amount);

    public override string ToString() => Amount.ToString("0.00", CultureInfo.InvariantCulture);
}
