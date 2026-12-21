using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Common;

public class MoneyTests
{
    [Theory]
    [InlineData("10", "10.00")]
    [InlineData("99.999", "100.00")]
    [InlineData("0.005", "0.01")]
    [InlineData("0.004", "0.00")]
    [InlineData("12.345", "12.35")]
    [InlineData("12.344", "12.34")]
    public void Of_RoundsHalfAwayFromZeroToTwoDecimals(string input, string expected)
    {
        var money = Money.Of(decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture));

        money.ToString().ShouldBe(expected);
    }

    [Fact]
    public void Of_AlwaysKeepsTwoDecimalPlacesInTheAmount()
    {
        Money.Of(100m).Amount.ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("100.00");
    }

    [Fact]
    public void Of_NegativeAmount_Throws()
    {
        var ex = Should.Throw<DomainValidationException>(() => Money.Of(-0.01m));

        ex.Field.ShouldBe("Amount");
    }

    [Fact]
    public void Of_TinyNegativeThatRoundsToZero_IsZero()
    {
        Money.Of(-0.004m).ShouldBe(Money.Zero);
    }

    [Fact]
    public void Zero_HasZeroAmount()
    {
        Money.Zero.Amount.ShouldBe(0m);
    }

    [Fact]
    public void Add_SumsAmounts()
    {
        (Money.Of(249.99m) + Money.Of(250m)).ShouldBe(Money.Of(499.99m));
    }

    [Fact]
    public void Multiply_ByQuantity_MultipliesAmount()
    {
        (Money.Of(160m) * 2).ShouldBe(Money.Of(320m));
    }

    [Fact]
    public void Multiply_ByNegativeQuantity_Throws()
    {
        Should.Throw<DomainValidationException>(() => Money.Of(10m) * -1);
    }

    [Fact]
    public void ComparisonOperators_CompareAmounts()
    {
        var small = Money.Of(499.99m);
        var large = Money.Of(500m);

        (small < large).ShouldBeTrue();
        (large < small).ShouldBeFalse();
        (large > small).ShouldBeTrue();
        (small > large).ShouldBeFalse();
        (small <= large).ShouldBeTrue();
        (large <= small).ShouldBeFalse();
        (large >= small).ShouldBeTrue();
        (small >= large).ShouldBeFalse();
        (large >= Money.Of(500m)).ShouldBeTrue();
        (large <= Money.Of(500m)).ShouldBeTrue();
    }

    [Fact]
    public void CompareTo_OrdersByAmountAndPutsNullFirst()
    {
        Money.Of(1m).CompareTo(Money.Of(2m)).ShouldBeLessThan(0);
        Money.Of(2m).CompareTo(Money.Of(1m)).ShouldBeGreaterThan(0);
        Money.Of(2m).CompareTo(Money.Of(2m)).ShouldBe(0);
        Money.Of(2m).CompareTo(null).ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Equality_IsByAmount()
    {
        Money.Of(40m).ShouldBe(Money.Of(40.00m));
        Money.Of(40m).ShouldNotBe(Money.Of(40.01m));
    }
}
