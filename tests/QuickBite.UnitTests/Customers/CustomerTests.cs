using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Customers;

public class CustomerTests
{
    private static readonly DateTimeOffset JoinedAt = new(2026, 12, 20, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void SignUp_SetsFieldsAndJoinTime()
    {
        var customer = Customer.SignUp(" Priya Sharma ", Email.Create("Priya@Example.com"), PhoneNumber.Create("9876543210"), JoinedAt);

        customer.Id.ShouldNotBe(Guid.Empty);
        customer.FullName.ShouldBe("Priya Sharma");
        customer.Email.Value.ShouldBe("priya@example.com");
        customer.Phone.Value.ShouldBe("9876543210");
        customer.JoinedAt.ShouldBe(JoinedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void SignUp_MissingFullName_Throws(string? fullName)
    {
        Should.Throw<DomainValidationException>(
                () => Customer.SignUp(fullName, Email.Create("a@b.in"), PhoneNumber.Create("9876543210"), JoinedAt))
            .Field.ShouldBe("FullName");
    }

    [Fact]
    public void SignUp_FullNameOver100Characters_Throws()
    {
        Should.Throw<DomainValidationException>(
            () => Customer.SignUp(new string('p', 101), Email.Create("a@b.in"), PhoneNumber.Create("9876543210"), JoinedAt));
    }
}
