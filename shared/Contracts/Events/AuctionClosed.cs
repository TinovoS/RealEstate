namespace RealEstate.Contracts.Events;

/// <summary>Sales: an auction ended. Notification tells the broker.</summary>
public sealed record AuctionClosed
{
    public required Guid AuctionId { get; init; }
    public required Guid PropertyId { get; init; }
    public required string BrokerEmail { get; init; }
    public required int BidCount { get; init; }
}
