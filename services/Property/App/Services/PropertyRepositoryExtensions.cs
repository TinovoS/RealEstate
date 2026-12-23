using Property.Core.Entities;
using Property.Core.Exceptions;
using Property.Core.Interfaces;

namespace Property.App.Services;

/// <summary>Loading a property for a seller, shared by the App services.</summary>
internal static class PropertyRepositoryExtensions
{
    /// <summary>The property if this seller owns it; otherwise "not found" for both cases, so nobody learns it exists.</summary>
    /// <exception cref="PropertyNotFoundException">No such property, or another seller's.</exception>
    public static async Task<RealEstateProperty> GetOwnedAsync(
        this IPropertyRepository properties, Guid sellerId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        return property is not null && property.IsOwnedBy(sellerId)
            ? property
            : throw new PropertyNotFoundException(propertyId);
    }
}
