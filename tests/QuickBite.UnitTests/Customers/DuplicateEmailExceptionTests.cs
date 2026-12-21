using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.UnitTests.Customers;

public class DuplicateEmailExceptionTests
{
    [Fact]
    public void FromSignUpCheck_NamesTheEmail()
    {
        var ex = new DuplicateEmailException(Email.Create("Priya@Example.com"));

        ex.Message.ShouldBe("A customer with email 'priya@example.com' already exists.");
        ex.Title.ShouldBe("The email address is already registered.");
        ex.ShouldBeAssignableTo<ConflictException>();
    }

    [Fact]
    public void FromDatabase_KeepsTheCause()
    {
        var cause = new InvalidOperationException("unique violation");

        var ex = new DuplicateEmailException(cause);

        ex.Message.ShouldBe("A customer with this email already exists.");
        ex.InnerException.ShouldBeSameAs(cause);
    }
}
