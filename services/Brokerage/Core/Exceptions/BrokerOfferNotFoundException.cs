namespace Brokerage.Core.Exceptions;

/// <summary>
/// No such offer, or it belongs to another broker (404). The same answer for both,
/// so nobody learns that another broker's offer exists.
/// </summary>
public sealed class BrokerOfferNotFoundException(Guid offerId)
    : Exception($"Offer {offerId} was not found.")
{
    /// <summary>The id that was asked for.</summary>
    public Guid OfferId { get; } = offerId;
}
