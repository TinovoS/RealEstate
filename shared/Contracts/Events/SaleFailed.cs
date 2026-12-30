namespace RealEstate.Contracts.Events;

/// <summary>Sales: the sale did not happen; the property can be offered again.</summary>
public sealed record SaleFailed
{
    public required Guid PropertyId { get; init; }
    public required Guid BrokerId { get; init; }
}
