namespace Brokerage.Core.Exceptions;

/// <summary>No property with this id is open for broker offers (404).</summary>
public sealed class OpenPropertyNotFoundException(Guid propertyId)
    : Exception($"Property {propertyId} is not open for broker offers.")
{
    /// <summary>The id that was asked for.</summary>
    public Guid PropertyId { get; } = propertyId;
}
