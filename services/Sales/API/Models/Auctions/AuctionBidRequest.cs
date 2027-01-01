using System.ComponentModel.DataAnnotations;

namespace Sales.Api.Models.Auctions;

/// <summary>Body to place a bid.</summary>
public sealed class AuctionBidRequest
{
    /// <summary>Auction to bid in.</summary>
    public required Guid AuctionId { get; set; }

    /// <summary>Price in whole euros.</summary>
    [Range(1, 1_000_000_000)]
    public required int Amount { get; set; }
}
