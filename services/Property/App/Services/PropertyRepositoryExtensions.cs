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

    /// <summary>
    /// The property if this user is its seller or its representing broker; otherwise "not found".
    /// Whether the user may change it now is <see cref="RealEstateProperty.EnsureCanBeEditedBy"/>.
    /// </summary>
    /// <exception cref="PropertyNotFoundException">No such property, or the user is neither its seller nor its broker.</exception>
    public static async Task<RealEstateProperty> GetManagedAsync(
        this IPropertyRepository properties, Guid userId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        return property is not null && (property.IsOwnedBy(userId) || property.IsRepresentedBy(userId))
            ? property
            : throw new PropertyNotFoundException(propertyId);
    }

    /// <summary>The property if this broker represents it; otherwise "not found".</summary>
    /// <exception cref="PropertyNotFoundException">No such property, or another broker's.</exception>
    public static async Task<RealEstateProperty> GetRepresentedAsync(
        this IPropertyRepository properties, Guid brokerId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        return property is not null && property.IsRepresentedBy(brokerId)
            ? property
            : throw new PropertyNotFoundException(propertyId);
    }
}
