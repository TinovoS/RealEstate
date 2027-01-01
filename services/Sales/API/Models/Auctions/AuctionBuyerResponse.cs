using Sales.Core.Entities.Auctions;

namespace Sales.Api.Models.Auctions;

/// <summary>Buyer in an auction, as the broker sees them.</summary>
public sealed class AuctionBuyerResponse
{
    /// <summary>Highest bid of the buyer.</summary>
    public required Guid BidId { get; init; }

    /// <summary>Buyer who placed the bid.</summary>
    public required Guid BuyerId { get; init; }

    /// <summary>Price in whole euros.</summary>
    public required int Amount { get; init; }

    /// <summary>Time of the bid (UTC).</summary>
    public required DateTimeOffset PlacedAt { get; init; }

    /// <summary>Creates the response from the highest bid of the buyer.</summary>
    public static AuctionBuyerResponse FromBid(AuctionBid bid)
    {
        return new AuctionBuyerResponse
        {
            BidId = bid.Id,
            BuyerId = bid.BuyerId,
            Amount = bid.Amount,
            PlacedAt = bid.PlacedAt,
        };
    }
}
