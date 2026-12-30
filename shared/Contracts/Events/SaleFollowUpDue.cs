namespace RealEstate.Contracts.Events;

/// <summary>
/// Sales: time to ask the broker and the buyer whether the sale went through.
/// <see cref="Attempt"/> 1 = 7 days after the contact exchange, 2 = 30 days after.
/// </summary>
public sealed record SaleFollowUpDue
{
    public required Guid SaleId { get; init; }
    public required string BrokerEmail { get; init; }
    public required string BuyerEmail { get; init; }
    public required int Attempt { get; init; }
}
