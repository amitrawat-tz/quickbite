namespace QuickBite.Domain.Common;

/// <summary>
/// The request is well formed, but a business rule blocks it, which can only be known after looking at
/// stored data (the restaurant is closed, a dish is unavailable). Maps to 422.
/// </summary>
public abstract class BusinessRuleViolationException : DomainException
{
    protected BusinessRuleViolationException(string message)
        : base(message)
    {
    }

    public override string Title => "The request breaks a business rule.";
}
