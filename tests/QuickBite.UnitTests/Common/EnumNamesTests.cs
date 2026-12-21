using QuickBite.Application.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Common;

public class EnumNamesTests
{
    [Theory]
    [InlineData("Starter", DishCategory.Starter)]
    [InlineData("maincourse", DishCategory.MainCourse)]
    [InlineData(" Beverage ", DishCategory.Beverage)]
    public void TryParse_AcceptsNamesInAnyCase(string value, DishCategory expected)
    {
        EnumNames.TryParse<DishCategory>(value, out var category).ShouldBeTrue();
        category.ShouldBe(expected);
        EnumNames.IsValid<DishCategory>(value).ShouldBeTrue();
        EnumNames.Parse<DishCategory>(value).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("Soup")]
    public void TryParse_RejectsAnythingElse(string? value)
    {
        EnumNames.TryParse<DishCategory>(value, out _).ShouldBeFalse();
        EnumNames.IsValid<DishCategory>(value).ShouldBeFalse();
        Should.Throw<ArgumentException>(() => EnumNames.Parse<DishCategory>(value))
            .Message.ShouldStartWith($"'{value}' is not a valid DishCategory.");
    }

    [Fact]
    public void OneOfMessage_ListsTheNamesInDeclarationOrder()
    {
        EnumNames.OneOfMessage<OrderStatus>("Status")
            .ShouldBe("Status must be one of: Placed, Preparing, OutForDelivery, Delivered, Cancelled.");
    }
}
