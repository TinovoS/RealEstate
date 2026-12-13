namespace RealEstate.Contracts.Events;

/// <summary>Sales: the property was sold.</summary>
public sealed record SaleCompleted
{
    public required Guid SaleId { get; init; }
    public required Guid PropertyId { get; init; }
    public required Guid SellerId { get; init; }
    public required Guid BrokerId { get; init; }
    public required Guid BuyerId { get; init; }
}
