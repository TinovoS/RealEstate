namespace RealEstate.Contracts.Events;

/// <summary>Brokerage: the seller and the chosen broker signed the representation contract.</summary>
public sealed record BrokerContractSigned
{
    public required Guid PropertyId { get; init; }
    public required Guid SellerId { get; init; }
    public required string SellerEmail { get; init; }
    public required Guid BrokerId { get; init; }
    public required string BrokerEmail { get; init; }
    public required decimal AgreedPrice { get; init; }
}
