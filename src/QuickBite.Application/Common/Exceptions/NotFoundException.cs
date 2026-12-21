namespace QuickBite.Application.Common.Exceptions;

/// <summary>
/// The restaurant, dish, customer or order the request names does not exist. Maps to 404.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, Guid id)
        : base($"{resource} '{id}' was not found.")
    {
        Resource = resource;
        ResourceId = id;
    }

    public string Resource { get; }

    public Guid ResourceId { get; }

    public static NotFoundException For<TResource>(Guid id) => new(typeof(TResource).Name, id);
}
