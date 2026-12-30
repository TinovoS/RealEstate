using Brokerage.Core.Entities;

namespace Brokerage.Core.Interfaces;

/// <summary>Broker offers (<c>brokerage_broker_offers</c>).</summary>
public interface IBrokerOfferRepository
{
    Task<BrokerOffer?> GetByIdAsync(Guid offerId, CancellationToken cancellationToken = default);

    /// <summary>The broker's offers, newest first.</summary>
    Task<IReadOnlyList<BrokerOffer>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken = default);

    /// <summary>All offers for the property, in any status.</summary>
    Task<IReadOnlyList<BrokerOffer>> ListByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>The broker's pending offer for the property (it may have expired), or <c>null</c>.</summary>
    Task<BrokerOffer?> FindPendingAsync(Guid propertyId, Guid brokerId, CancellationToken cancellationToken = default);

    void Add(BrokerOffer offer);

    /// <summary>Saves every change of this request: offers, and the property they belong to (same unit of work).</summary>

    /// <exception cref="Exceptions.BrokerOfferConflictException">Another pending offer of the same broker for the same property was saved at the same moment.</exception>
    /// <exception cref="Exceptions.BrokerOfferConcurrencyException">The offer or its property was changed by someone else in the meantime.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
