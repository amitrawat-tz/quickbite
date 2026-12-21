using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Common;

public class DomainExceptionTests
{
    private sealed class SomeConflict() : ConflictException("conflict");

    private sealed class SomeRuleViolation() : BusinessRuleViolationException("rule");

    [Fact]
    public void Conflict_HasConflictTitleAndNoExtensions()
    {
        var ex = new SomeConflict();

        ex.Title.ShouldBe("The request conflicts with the current state.");
        ex.Extensions.ShouldBeEmpty();
        ex.Message.ShouldBe("conflict");
    }

    [Fact]
    public void BusinessRuleViolation_HasRuleTitle()
    {
        new SomeRuleViolation().Title.ShouldBe("The request breaks a business rule.");
    }

    [Fact]
    public void DomainValidation_KeepsFieldAndHasValidationTitle()
    {
        var ex = new DomainValidationException("Price", "Price must be greater than 0.");

        ex.Field.ShouldBe("Price");
        ex.Message.ShouldBe("Price must be greater than 0.");
        ex.Title.ShouldBe("One or more validation errors occurred.");
    }
}
