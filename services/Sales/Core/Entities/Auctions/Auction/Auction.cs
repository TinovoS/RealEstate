using Sales.Core.Entities.Transactions;
using Sales.Core.Exceptions;

namespace Sales.Core.Entities.Auctions;

/// <summary>Auction for one property. All prices are in whole euros.</summary>
public sealed class Auction
{
    /// <summary>Creates an auction that is open until its end time.</summary>
    public Auction(Guid id, Guid propertyId, int startingPrice, int minimumStep, DateTimeOffset endsAt)
    {
        Id = id;
        PropertyId = propertyId;
        StartingPrice = startingPrice;
        MinimumStep = minimumStep;
        EndsAt = endsAt;
    }

    /// <summary>Auction id.</summary>
    public Guid Id { get; private set; }

    /// <summary>Property for sale.</summary>
    public Guid PropertyId { get; private set; }

    /// <summary>Lowest first bid.</summary>
    public int StartingPrice { get; private set; }

    /// <summary>Lowest difference between two bids.</summary>
    public int MinimumStep { get; private set; }

    /// <summary>End time (UTC).</summary>
    public DateTimeOffset EndsAt { get; private set; }

    /// <summary>Time when the other services heard about the end (UTC). Null until then.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Time when the auction ended without a sale (UTC). The property can then have a new auction.</summary>
    public DateTimeOffset? FailedAt { get; private set; }

    /// <summary>Time when the other services heard about the sale (UTC). Null until then.</summary>
    public DateTimeOffset? SoldAt { get; private set; }

    /// <summary>Creates the next bid. Throws <see cref="ConflictException"/> when it is too late or too low.</summary>
    public AuctionBid PlaceBid(Guid buyerId, int amount, AuctionBid? highestBid, DateTimeOffset now)
    {
        if (now >= EndsAt)
        {
            throw new ConflictException("The auction has ended.");
        }

        var lowestAmount = highestBid is null ? StartingPrice : highestBid.Amount + MinimumStep;

        if (amount < lowestAmount)
        {
            throw new ConflictException($"The bid must be at least {lowestAmount} €.");
        }

        var number = highestBid is null ? 1 : highestBid.Number + 1;

        return new AuctionBid(Guid.CreateVersion7(), Id, number, buyerId, amount, now);
    }

    /// <summary>Marks an ended auction as closed.</summary>
    public void Close(DateTimeOffset now)
    {
        ClosedAt = now;
    }

    /// <summary>Creates a transaction with the buyer of a bid. Throws <see cref="ConflictException"/> when it is too early or too late.</summary>
    public Transaction ChooseBuyer(Guid brokerId, AuctionBid bid, DateTimeOffset now)
    {
        ThrowIfNotClosedOrFailed();

        return new Transaction(Guid.CreateVersion7(), Id, PropertyId, brokerId, bid.BuyerId, bid.Amount, now);
    }

    /// <summary>Gives up the sale. Throws <see cref="ConflictException"/> when it is too early or too late.</summary>
    public void EndWithoutSale(DateTimeOffset now)
    {
        ThrowIfNotClosedOrFailed();

        FailedAt = now;
    }

    /// <summary>Marks the property as sold in this auction.</summary>
    public void MarkSold(DateTimeOffset now)
    {
        SoldAt = now;
    }

    private void ThrowIfNotClosedOrFailed()
    {
        if (ClosedAt is null)
        {
            throw new ConflictException("The auction is not closed yet.");
        }

        if (FailedAt is not null)
        {
            throw new ConflictException("The auction ended without a sale.");
        }
    }
}
