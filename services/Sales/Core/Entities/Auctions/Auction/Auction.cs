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
}
