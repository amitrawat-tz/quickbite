namespace QuickBite.Domain.Common;

/// <summary>
/// A rule of the domain was broken. The API turns subclasses into problem details; anything in
/// <see cref="Extensions"/> is added to the response body so clients get structured data, not just text.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }

    protected DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public abstract string Title { get; }

    public virtual IReadOnlyDictionary<string, object?> Extensions =>
        System.Collections.ObjectModel.ReadOnlyDictionary<string, object?>.Empty;
}
