namespace QuickBite.Domain.Common;

/// <summary>
/// The request is valid, but it conflicts with the current state of what it targets
/// (a duplicate email, a status change that is not allowed now). Maps to 409.
/// </summary>
public abstract class ConflictException : DomainException
{
    protected ConflictException(string message)
        : base(message)
    {
    }

    protected ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public override string Title => "The request conflicts with the current state.";
}
