namespace RealEstate.Contracts.Events;

/// <summary>Property: the seller opened a property for broker offers.</summary>
public sealed record PropertyOpenedForBrokers
{
    public required Guid PropertyId { get; init; }
    public required Guid SellerId { get; init; }
    public required string Title { get; init; }
    public required string City { get; init; }
}
