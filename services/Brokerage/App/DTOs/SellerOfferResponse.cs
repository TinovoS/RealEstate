using Brokerage.Core.Entities;
using Brokerage.Core.Enums;

namespace Brokerage.App.DTOs;

/// <summary>
/// An offer as the seller sees it. The broker's conversion and rating come later (BR-5 and the Review service);
/// until then the seller sees the broker's name and the offer itself.
/// </summary>
public sealed record SellerOfferResponse
{
    public required Guid Id { get; init; }

    public required Guid PropertyId { get; init; }

    public required Guid BrokerId { get; init; }

    public required string BrokerName { get; init; }

    public required decimal Amount { get; init; }

    public required string Message { get; init; }

    public required DateTimeOffset ValidUntil { get; init; }

    /// <summary>Pending, Accepted, Rejected, Withdrawn or Expired.</summary>
    public required BrokerOfferStatus Status { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ClosedAt { get; init; }

    public static SellerOfferResponse From(BrokerOffer offer, DateTimeOffset now) => new()
    {
        Id = offer.Id,
        PropertyId = offer.PropertyId,
        BrokerId = offer.BrokerId,
        BrokerName = offer.BrokerName,
        Amount = offer.Amount,
        Message = offer.Message,
        ValidUntil = offer.ValidUntil,
        Status = offer.StatusAt(now),
        CreatedAt = offer.CreatedAt,
        ClosedAt = offer.ClosedAt,
    };
}
