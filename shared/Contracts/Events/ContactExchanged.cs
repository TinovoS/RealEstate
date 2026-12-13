namespace RealEstate.Contracts.Events;

/// <summary>Sales: the broker and a buyer agreed to exchange contacts. Notification sends each the other's email.</summary>
public sealed record ContactExchanged
{
    public required Guid PropertyId { get; init; }
    public required Guid BrokerId { get; init; }
    public required string BrokerEmail { get; init; }
    public required Guid BuyerId { get; init; }
    public required string BuyerEmail { get; init; }
}
