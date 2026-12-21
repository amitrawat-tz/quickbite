using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Common;

public class GuardTests
{
    [Fact]
    public void Required_TrimsValue()
    {
        Guard.Required("  Saffron Table ", "Name", 100).ShouldBe("Saffron Table");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Required_MissingValue_Throws(string? value)
    {
        var ex = Should.Throw<DomainValidationException>(() => Guard.Required(value, "Name", 100));

        ex.Field.ShouldBe("Name");
        ex.Message.ShouldBe("Name is required.");
    }

    [Fact]
    public void Required_TooLong_Throws()
    {
        var ex = Should.Throw<DomainValidationException>(() => Guard.Required(new string('a', 11), "Name", 10));

        ex.Message.ShouldBe("Name must be at most 10 characters.");
    }

    [Fact]
    public void Required_AtMaxLength_IsAccepted()
    {
        Guard.Required(new string('a', 10), "Name", 10).Length.ShouldBe(10);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Optional_EmptyValue_BecomesNull(string? value)
    {
        Guard.Optional(value, "Description", 10).ShouldBeNull();
    }

    [Fact]
    public void Optional_TrimsValue()
    {
        Guard.Optional(" spicy ", "Description", 10).ShouldBe("spicy");
    }

    [Fact]
    public void Optional_TooLong_Throws()
    {
        Should.Throw<DomainValidationException>(() => Guard.Optional(new string('a', 11), "Description", 10));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void InRange_InsideRange_ReturnsValue(int value)
    {
        Guard.InRange(value, 1, 10, "Quantity").ShouldBe(value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void InRange_OutsideRange_Throws(int value)
    {
        var ex = Should.Throw<DomainValidationException>(() => Guard.InRange(value, 1, 10, "Quantity"));

        ex.Message.ShouldBe("Quantity must be between 1 and 10.");
    }
}
