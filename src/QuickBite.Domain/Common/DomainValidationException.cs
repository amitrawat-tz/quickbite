namespace QuickBite.Domain.Common;

/// <summary>
/// An invariant guard rejected a value. Request validators normally catch the same problem first,
/// so seeing this in production means a validator is missing a rule.
/// </summary>
public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string field, string message)
        : base(message)
    {
        Field = field;
    }

    public string Field { get; }

    public override string Title => "One or more validation errors occurred.";
}
