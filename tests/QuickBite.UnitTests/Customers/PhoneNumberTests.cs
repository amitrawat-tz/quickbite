using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Customers;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("9876543210", "9876543210")]
    [InlineData(" 0123456789 ", "0123456789")]
    public void Create_AcceptsTenDigits(string value, string stored)
    {
        PhoneNumber.Create(value).Value.ShouldBe(stored);
        PhoneNumber.Create(value).ToString().ShouldBe(stored);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("987654321")]
    [InlineData("98765432101")]
    [InlineData("98765 43210")]
    [InlineData("98765-43210")]
    [InlineData("+919876543210")]
    [InlineData("98765abcde")]
    [InlineData("٩٨٧٦٥٤٣٢١٠")]
    public void Create_RejectsAnythingElse(string? value)
    {
        PhoneNumber.IsValid(value).ShouldBeFalse();

        var ex = Should.Throw<DomainValidationException>(() => PhoneNumber.Create(value));
        ex.Field.ShouldBe("Phone");
        ex.Message.ShouldBe("Phone must be exactly 10 digits.");
    }
}
