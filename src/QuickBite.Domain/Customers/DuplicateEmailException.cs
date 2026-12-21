using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

public sealed class DuplicateEmailException : ConflictException
{
    /// <summary>Thrown by the sign-up check, which knows the email.</summary>
    public DuplicateEmailException(Email email)
        : base($"A customer with email '{email}' already exists.")
    {
    }

    /// <summary>Thrown when the unique index catches two sign-ups racing each other.</summary>
    public DuplicateEmailException(Exception innerException)
        : base("A customer with this email already exists.", innerException)
    {
    }

    public override string Title => "The email address is already registered.";
}
