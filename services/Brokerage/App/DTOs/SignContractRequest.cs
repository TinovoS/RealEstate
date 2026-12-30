namespace Brokerage.App.DTOs;

/// <summary>The body of <c>POST /contracts</c>: the offer the seller accepted.</summary>
public sealed record SignContractRequest
{
    public Guid? OfferId { get; init; }
}
