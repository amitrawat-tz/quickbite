using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Orders;

public class DeliveryFeePolicyTests
{
    private readonly DeliveryFeePolicy _policy = new(Money.Of(40m), Money.Of(500m));

    [Theory]
    [InlineData(0.01, 40)]
    [InlineData(499.99, 40)]
    [InlineData(500, 0)]
    [InlineData(500.01, 0)]
    [InlineData(2500, 0)]
    public void FeeFor_ChargesBelowTheThresholdOnly(double subtotal, int expectedFee)
    {
        _policy.FeeFor(Money.Of((decimal)subtotal)).ShouldBe(Money.Of(expectedFee));
    }

    [Fact]
    public void FeeFor_ZeroThreshold_NeverCharges()
    {
        new DeliveryFeePolicy(Money.Of(40m), Money.Zero).FeeFor(Money.Of(1m)).ShouldBe(Money.Zero);
    }

    [Fact]
    public void NegativeValues_CannotBeExpressed()
    {
        // Money refuses negative amounts, so a policy with a negative fee or threshold cannot be built.
        Should.Throw<DomainValidationException>(() => new DeliveryFeePolicy(Money.Of(-1m), Money.Of(500m)));
    }
}
