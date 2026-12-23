using Property.App.DTOs;

namespace Property.App.Services;

/// <summary>
/// What a seller does with their own properties. Every method takes the seller id from the token;
/// a property of another seller behaves as if it did not exist (<see cref="Core.Exceptions.PropertyNotFoundException"/>).
/// </summary>
public interface ISellerPropertyService
{
    /// <summary>Creates a property in Draft.</summary>
    Task<SellerPropertyResponse> CreateAsync(Guid sellerId, PropertyDetailsRequest request, CancellationToken cancellationToken);

    /// <summary>The seller's properties, newest first.</summary>
    Task<IReadOnlyList<SellerPropertyResponse>> ListMineAsync(Guid sellerId, CancellationToken cancellationToken);

    /// <summary>One of the seller's properties.</summary>
    Task<SellerPropertyResponse> GetMineAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken);

    /// <summary>Replaces the details of a draft.</summary>
    Task<SellerPropertyResponse> UpdateAsync(Guid sellerId, Guid propertyId, PropertyDetailsRequest request, CancellationToken cancellationToken);

    /// <summary>Deletes a draft.</summary>
    Task DeleteAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken);

    /// <summary>Draft → OpenForBrokers, then publishes <c>PropertyOpenedForBrokers</c>.</summary>
    Task<SellerPropertyResponse> OpenForBrokersAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken);
}
