namespace Brokerage.App.DTOs;

/// <summary>The offers for one of the seller's properties and whether a broker was already chosen.</summary>
public sealed record PropertyOffersResponse
{
    public required Guid PropertyId { get; init; }

    public required string PropertyTitle { get; init; }

    /// <summary>The accepted offer, or <c>null</c> while the seller is still choosing.</summary>
    public Guid? ChosenOfferId { get; init; }

    public DateTimeOffset? BrokerChosenAt { get; init; }

    /// <summary>The accepted offer first, then active offers (highest amount first), then the closed ones (newest first).</summary>
    public required IReadOnlyList<SellerOfferResponse> Offers { get; init; }
}
