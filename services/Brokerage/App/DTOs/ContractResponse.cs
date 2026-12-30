using Brokerage.Core.Entities;

namespace Brokerage.App.DTOs;

/// <summary>A contract as its seller or broker sees it; both parties see each other's email.</summary>
public sealed record ContractResponse
{
    public required Guid Id { get; init; }

    public required Guid PropertyId { get; init; }

    /// <summary>The property's title (empty if Brokerage no longer knows the property).</summary>
    public required string PropertyTitle { get; init; }

    public required Guid OfferId { get; init; }

    public required Guid SellerId { get; init; }

    public required string SellerEmail { get; init; }

    public required Guid BrokerId { get; init; }

    public required string BrokerEmail { get; init; }

    public required decimal AgreedPrice { get; init; }

    public required DateTimeOffset SignedAt { get; init; }

    /// <summary>When the broker sold the property; null while it is not sold.</summary>
    public DateTimeOffset? SoldAt { get; init; }

    /// <summary>When a sale first failed; null when no sale failed.</summary>
    public DateTimeOffset? SaleFailedAt { get; init; }

    public static ContractResponse From(RepresentationContract contract, OpenProperty? property) => new()
    {
        Id = contract.Id,
        PropertyId = contract.PropertyId,
        PropertyTitle = property?.Title ?? string.Empty,
        OfferId = contract.OfferId,
        SellerId = contract.SellerId,
        SellerEmail = contract.SellerEmail,
        BrokerId = contract.BrokerId,
        BrokerEmail = contract.BrokerEmail,
        AgreedPrice = contract.AgreedPrice,
        SignedAt = contract.SignedAt,
        SoldAt = contract.SoldAt,
        SaleFailedAt = contract.SaleFailedAt,
    };
}
