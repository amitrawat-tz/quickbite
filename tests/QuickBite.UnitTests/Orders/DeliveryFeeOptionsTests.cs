using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using QuickBite.Application;
using QuickBite.Application.Orders;
using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Orders;

public class DeliveryFeeOptionsTests
{
    private static DeliveryFeeOptions Resolve(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(s => $"DeliveryFee:{s.Key}", s => (string?)s.Value))
            .Build();

        using var provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddApplication()
            .BuildServiceProvider();

        return provider.GetRequiredService<IOptions<DeliveryFeeOptions>>().Value;
    }

    [Fact]
    public void Defaults_AreTheBriefsValues()
    {
        var options = Resolve();

        options.ToPolicy().ShouldBe(new Domain.Orders.DeliveryFeePolicy(Money.Of(40m), Money.Of(500m)));
    }

    [Fact]
    public void Configuration_OverridesTheDefaults()
    {
        var options = Resolve(("Fee", "25.5"), ("FreeDeliveryThreshold", "750"));

        options.Fee.ShouldBe(25.5m);
        options.FreeDeliveryThreshold.ShouldBe(750m);
    }

    [Theory]
    [InlineData("Fee")]
    [InlineData("FreeDeliveryThreshold")]
    public void NegativeValue_FailsValidation(string key)
    {
        var ex = Should.Throw<OptionsValidationException>(() => Resolve((key, "-1")));

        ex.Message.ShouldBe("DeliveryFee:Fee and DeliveryFee:FreeDeliveryThreshold must not be negative.");
    }
}
