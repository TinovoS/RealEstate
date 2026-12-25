using Brokerage.Core.Entities;
using Brokerage.Core.Enums;

namespace Brokerage.App.DTOs;

/// <summary>An offer as its broker sees it.</summary>
public sealed record BrokerOfferResponse
{
    public required Guid Id { get; init; }

    public required Guid PropertyId { get; init; }

    /// <summary>The property's title (empty if Brokerage no longer knows the property).</summary>
    public required string PropertyTitle { get; init; }

    public required string PropertyCity { get; init; }

    public required decimal Amount { get; init; }

    public required string Message { get; init; }

    public required DateTimeOffset ValidUntil { get; init; }

    /// <summary>Pending, Accepted, Rejected, Withdrawn or Expired (a pending offer past its date).</summary>
    public required BrokerOfferStatus Status { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ClosedAt { get; init; }

    public static BrokerOfferResponse From(BrokerOffer offer, OpenProperty? property, DateTimeOffset now) => new()
    {
        Id = offer.Id,
        PropertyId = offer.PropertyId,
        PropertyTitle = property?.Title ?? string.Empty,
        PropertyCity = property?.City ?? string.Empty,
        Amount = offer.Amount,
        Message = offer.Message,
        ValidUntil = offer.ValidUntil,
        Status = offer.StatusAt(now),
        CreatedAt = offer.CreatedAt,
        ClosedAt = offer.ClosedAt,
    };
}
