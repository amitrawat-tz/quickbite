using QuickBite.Domain.Common;

namespace QuickBite.Application.Common.Exceptions;

/// <summary>
/// Another request changed the same record between this request reading and saving it. Maps to 409, so the
/// client reloads instead of the second write silently overwriting the first.
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : ConflictException("The data was changed by another request at the same time. Reload it and try again.", innerException)
{
    public override string Title => "The request conflicts with a concurrent change.";
}
