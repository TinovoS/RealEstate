using Property.Core.Entities;
using Property.Core.Search;

namespace Property.Core.Interfaces;

/// <summary>Reads and saves properties. Changes are written only by <see cref="SaveChangesAsync"/>.</summary>
public interface IPropertyRepository
{
    /// <summary>The property with this id, or <c>null</c>.</summary>
    Task<RealEstateProperty?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The seller's properties, newest first.</summary>
    Task<IReadOnlyList<RealEstateProperty>> ListBySellerAsync(Guid sellerId, CancellationToken cancellationToken);

    /// <summary>The properties this broker represents (or represented), newest contract first.</summary>
    Task<IReadOnlyList<RealEstateProperty>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken);

    /// <summary>One page of the properties that match, in the chosen order, with their images (read only).</summary>
    Task<PagedResult<RealEstateProperty>> SearchAsync(PropertySearchCriteria criteria, CancellationToken cancellationToken);

    /// <summary>Adds a new property (saved with <see cref="SaveChangesAsync"/>).</summary>
    void Add(RealEstateProperty property);

    /// <summary>Removes a property (saved with <see cref="SaveChangesAsync"/>).</summary>
    void Remove(RealEstateProperty property);

    /// <summary>Writes all changes.</summary>
    /// <exception cref="Exceptions.PropertyConcurrencyException">Someone else changed the property in the meantime.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
