using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Customers;

public class EmailTests
{
    [Fact]
    public void Create_TrimsAndLowerCases()
    {
        Email.Create("  Priya.Sharma@Example.COM ").Value.ShouldBe("priya.sharma@example.com");
    }

    [Fact]
    public void Equality_IgnoresOriginalCasing()
    {
        Email.Create("PRIYA@example.com").ShouldBe(Email.Create("priya@EXAMPLE.com"));
    }

    [Fact]
    public void ToString_ReturnsTheValue()
    {
        Email.Create("a@b.in").ToString().ShouldBe("a@b.in");
    }

    [Theory]
    [InlineData("priya@example.com")]
    [InlineData("first.last+food@mail.example.co.in")]
    [InlineData(" a@b.in ")]
    public void IsValid_AcceptsPracticalAddresses(string value)
    {
        Email.IsValid(value).ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("priya.example.com")]
    [InlineData("@example.com")]
    [InlineData("priya@")]
    [InlineData("priya@example")]
    [InlineData("priya@@example.com")]
    [InlineData("pri ya@example.com")]
    [InlineData("priya@example.")]
    public void IsValid_RejectsMalformedAddresses(string? value)
    {
        Email.IsValid(value).ShouldBeFalse();
    }

    [Fact]
    public void IsValid_EnforcesTheLengthLimit()
    {
        var domain = "@example.com";
        Email.IsValid(new string('a', Email.MaxLength - domain.Length) + domain).ShouldBeTrue();
        Email.IsValid(new string('a', Email.MaxLength - domain.Length + 1) + domain).ShouldBeFalse();
    }

    [Fact]
    public void Create_InvalidValue_Throws()
    {
        var ex = Should.Throw<DomainValidationException>(() => Email.Create("not-an-email"));

        ex.Field.ShouldBe("Email");
        ex.Message.ShouldBe("Email must be a valid email address.");
    }
}
