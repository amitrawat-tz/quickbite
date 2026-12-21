namespace QuickBite.Domain.Common;

/// <summary>
/// Base for everything with an identity. Two entities are the same when they have the same type and id,
/// whatever their other values.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected init; }

    public override bool Equals(object? obj) =>
        obj is Entity other && other.GetType() == GetType() && other.Id == Id;

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
