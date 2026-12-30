namespace Property.Core.Exceptions;

/// <summary>
/// No such property, or it belongs to someone else (404). The same answer for both,
/// so nobody learns that another seller's property exists.
/// </summary>
public sealed class PropertyNotFoundException(Guid propertyId)
    : Exception($"Property {propertyId} was not found.")
{
    /// <summary>The id that was asked for.</summary>
    public Guid PropertyId { get; } = propertyId;
}
