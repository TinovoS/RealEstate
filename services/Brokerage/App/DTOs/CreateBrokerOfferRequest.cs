using Brokerage.Core.Entities;

namespace Brokerage.App.DTOs;

/// <summary>
/// The body of <c>POST /broker-offers</c>. Everything is optional here so that a missing field comes back
/// as a clear error for that field; the rules are in <see cref="BrokerOffer.Validate"/>.
/// </summary>
public sealed record CreateBrokerOfferRequest
{
    /// <summary>A property open for broker offers.</summary>
    public Guid? PropertyId { get; init; }

    /// <inheritdoc cref="BrokerOffer.Amount"/>
    public decimal? Amount { get; init; }

    /// <summary>The broker's message to the seller (10–2000 characters).</summary>
    public string? Message { get; init; }

    /// <summary>Until when the offer is valid: in the future, at most 90 days ahead.</summary>
    public DateTimeOffset? ValidUntil { get; init; }
}
