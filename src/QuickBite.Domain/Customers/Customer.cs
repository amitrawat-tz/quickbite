using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

public sealed class Customer : Entity
{
    public const int FullNameMaxLength = 100;

    private Customer()
    {
    }

    public string FullName { get; private set; } = null!;

    public Email Email { get; private set; } = null!;

    public PhoneNumber Phone { get; private set; } = null!;

    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>
    /// Email uniqueness is not checked here: it needs every other customer, so the sign-up handler checks it
    /// and a unique index backs it up.
    /// </summary>
    public static Customer SignUp(string? fullName, Email email, PhoneNumber phone, DateTimeOffset joinedAt) => new()
    {
        Id = Guid.CreateVersion7(),
        FullName = Guard.Required(fullName, nameof(FullName), FullNameMaxLength),
        Email = email,
        Phone = phone,
        JoinedAt = joinedAt,
    };
}
