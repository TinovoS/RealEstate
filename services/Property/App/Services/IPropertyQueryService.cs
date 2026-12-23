using Property.App.DTOs;

namespace Property.App.Services;

/// <summary>Reading properties for everyone else than their seller: the public list, the detail and the brokers' list.</summary>
public interface IPropertyQueryService
{
    /// <summary>Properties everyone may see (Represented, Listed, Sold), filtered, 20 per page.</summary>
    Task<PagedResponse<PropertyCardResponse>> SearchPublicAsync(PropertySearchRequest request, CancellationToken cancellationToken);

    /// <summary>Properties open for broker offers, filtered, 20 per page. For brokers only.</summary>
    Task<PagedResponse<PropertyCardResponse>> SearchOpenForBrokersAsync(PropertySearchRequest request, CancellationToken cancellationToken);

    /// <summary>One property, if this user may see it (<c>RealEstateProperty.CanBeViewedBy</c>); otherwise not found.</summary>
    Task<PublicPropertyResponse> GetAsync(Guid propertyId, Guid? userId, bool isBroker, CancellationToken cancellationToken);
}
