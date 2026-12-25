using Brokerage.App.DTOs;

namespace Brokerage.App.Services;

/// <summary>A broker's own offers (BR-2).</summary>
public interface IBrokerOfferService
{
    /// <summary>Sends a new offer for a property open for brokers.</summary>
    /// <exception cref="Core.Exceptions.BusinessRuleViolationException">Broken rules, by field (400).</exception>
    /// <exception cref="Core.Exceptions.OpenPropertyNotFoundException">The property is not open for brokers (404).</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConflictException">The broker already has an active offer for it, or the seller already chose a broker (409).</exception>
    Task<BrokerOfferResponse> CreateAsync(Guid brokerId, string? brokerName, CreateBrokerOfferRequest request, CancellationToken cancellationToken = default);

    /// <summary>The broker's offers, newest first.</summary>
    Task<IReadOnlyList<BrokerOfferResponse>> ListMineAsync(Guid brokerId, CancellationToken cancellationToken = default);

    /// <exception cref="Core.Exceptions.BrokerOfferNotFoundException">No such offer, or another broker's (404).</exception>
    Task<BrokerOfferResponse> GetMineAsync(Guid brokerId, Guid offerId, CancellationToken cancellationToken = default);

    /// <summary>Takes an active offer back; the broker can then send a new one.</summary>
    /// <exception cref="Core.Exceptions.BrokerOfferNotFoundException">No such offer, or another broker's (404).</exception>
    /// <exception cref="Core.Exceptions.BrokerOfferConflictException">The offer is not active (409).</exception>
    Task<BrokerOfferResponse> WithdrawAsync(Guid brokerId, Guid offerId, CancellationToken cancellationToken = default);
}
