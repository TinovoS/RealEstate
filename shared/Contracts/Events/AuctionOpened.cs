namespace RealEstate.Contracts.Events;

/// <summary>Sales: an auction for a property started.</summary>
public sealed record AuctionOpened
{
    public required Guid PropertyId { get; init; }
    public required Guid AuctionId { get; init; }
    public required DateTimeOffset EndsAt { get; init; }
}
