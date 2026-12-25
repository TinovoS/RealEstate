using Brokerage.App.DTOs;

namespace Brokerage.App.Services;

/// <summary>The seller looks at the offers for a property and chooses a broker (BR-3).</summary>
public interface ISellerOfferService
{
    /// <exception cref="Core.Exceptions.OpenPropertyNotFoundException">No such open property, or another seller's (404).</exception>
    Task<PropertyOffersResponse> ListForPropertyAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>Accepts one active offer; every other active offer for the property is rejected.</summary>
    /// <exception cref="Core.Exceptions.BrokerOfferNotFoundException">No such offer, or for another seller's property (404).</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConflictException">The offer is not active, or a broker was already chosen (409).</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConcurrencyException">Something changed at the same moment (409).</exception>
    Task<PropertyOffersResponse> AcceptAsync(Guid sellerId, string sellerEmail, Guid offerId, CancellationToken cancellationToken = default);
}
