using Sales.Core.Entities.Auctions;

namespace Sales.Api.Models.Auctions;

/// <summary>Bid as buyers see it. It never shows who placed it.</summary>
public sealed class AuctionBidResponse
{
    /// <summary>Price in whole euros.</summary>
    public required int Amount { get; init; }

    /// <summary>Time of the bid (UTC).</summary>
    public required DateTimeOffset PlacedAt { get; init; }

    /// <summary>Creates the response from a bid.</summary>
    public static AuctionBidResponse FromBid(AuctionBid bid)
    {
        return new AuctionBidResponse
        {
            Amount = bid.Amount,
            PlacedAt = bid.PlacedAt,
        };
    }
}
