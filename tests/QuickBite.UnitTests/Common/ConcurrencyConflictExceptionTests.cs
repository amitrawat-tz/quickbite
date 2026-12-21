using QuickBite.Application.Common.Exceptions;
using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Common;

public class ConcurrencyConflictExceptionTests
{
    [Fact]
    public void KeepsTheCauseAndIsAConflict()
    {
        var cause = new InvalidOperationException("row changed");

        var ex = new ConcurrencyConflictException(cause);

        ex.ShouldBeAssignableTo<ConflictException>();
        ex.InnerException.ShouldBeSameAs(cause);
        ex.Title.ShouldBe("The request conflicts with a concurrent change.");
        ex.Message.ShouldBe("The data was changed by another request at the same time. Reload it and try again.");
    }
}
