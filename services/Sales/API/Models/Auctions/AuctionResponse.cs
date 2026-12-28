using Sales.Core.Entities.Auctions;

namespace Sales.Api.Models.Auctions;

/// <summary>Auction. It never has data about the seller.</summary>
public sealed class AuctionResponse
{
    /// <summary>Auction id.</summary>
    public required Guid Id { get; init; }

    /// <summary>Property for sale.</summary>
    public required Guid PropertyId { get; init; }

    /// <summary>Lowest first bid.</summary>
    public required int StartingPrice { get; init; }

    /// <summary>Lowest difference between two bids.</summary>
    public required int MinimumStep { get; init; }

    /// <summary>End time (UTC).</summary>
    public required DateTimeOffset EndsAt { get; init; }

    /// <summary>Creates the response from an auction.</summary>
    public static AuctionResponse FromAuction(Auction auction)
    {
        return new AuctionResponse
        {
            Id = auction.Id,
            PropertyId = auction.PropertyId,
            StartingPrice = auction.StartingPrice,
            MinimumStep = auction.MinimumStep,
            EndsAt = auction.EndsAt,
        };
    }
}
