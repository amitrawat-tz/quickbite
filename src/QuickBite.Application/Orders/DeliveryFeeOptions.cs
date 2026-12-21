using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>Bound from the "DeliveryFee" configuration section and checked at startup.</summary>
public sealed class DeliveryFeeOptions
{
    public const string SectionName = "DeliveryFee";

    public decimal Fee { get; set; } = 40m;

    public decimal FreeDeliveryThreshold { get; set; } = 500m;

    public bool IsValid() => Fee >= 0 && FreeDeliveryThreshold >= 0;

    public DeliveryFeePolicy ToPolicy() => new(Money.Of(Fee), Money.Of(FreeDeliveryThreshold));
}
