namespace Sales.Core.Entities.Auctions;

/// <summary>Bid of a buyer in an auction, in whole euros.</summary>
public sealed class AuctionBid
{
    /// <summary>Creates a bid. Use <see cref="Auction.PlaceBid"/>, which checks the rules.</summary>
    internal AuctionBid(Guid id, Guid auctionId, int number, Guid buyerId, int amount, DateTimeOffset placedAt)
    {
        Id = id;
        AuctionId = auctionId;
        Number = number;
        BuyerId = buyerId;
        Amount = amount;
        PlacedAt = placedAt;
    }

    /// <summary>Bid id.</summary>
    public Guid Id { get; private set; }

    /// <summary>Auction of the bid.</summary>
    public Guid AuctionId { get; private set; }

    /// <summary>Position in the auction, from 1. The last bid is always the highest.</summary>
    public int Number { get; private set; }

    /// <summary>Buyer who placed the bid. Other buyers must never see this id.</summary>
    public Guid BuyerId { get; private set; }

    /// <summary>Price that the buyer offers.</summary>
    public int Amount { get; private set; }

    /// <summary>Time of the bid (UTC).</summary>
    public DateTimeOffset PlacedAt { get; private set; }
}
