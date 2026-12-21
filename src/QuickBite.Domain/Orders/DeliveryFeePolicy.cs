using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

/// <summary>
/// The delivery fee rule. The numbers come from configuration; the rule itself lives here.
/// </summary>
public sealed record DeliveryFeePolicy(Money Fee, Money FreeDeliveryThreshold)
{
    public Money FeeFor(Money subtotal) => subtotal < FreeDeliveryThreshold ? Fee : Money.Zero;
}
