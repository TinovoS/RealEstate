using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.App.DTOs;

/// <summary>
/// A property as its representing broker sees it (PR-6): with the address, which the broker needs for viewings,
/// and the agreed price, but never the seller's id or expected price.
/// </summary>
public sealed class BrokerPropertyResponse
{
    public required Guid Id { get; init; }
    public required PropertyStatus Status { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required PropertyType Type { get; init; }
    public required string City { get; init; }
    public required string Municipality { get; init; }
    public required string Address { get; init; }
    public required decimal AreaM2 { get; init; }
    public decimal? Rooms { get; init; }
    public int? Floor { get; init; }
    public int? TotalFloors { get; init; }
    public int? YearBuilt { get; init; }
    public HeatingType? Heating { get; init; }
    public PropertyCondition? Condition { get; init; }
    public required bool IsFurnished { get; init; }
    public required bool HasElevator { get; init; }
    public required bool HasTerrace { get; init; }
    public required bool HasParking { get; init; }
    public required bool IsRegistered { get; init; }

    /// <summary>The price from the contract, shown to everyone as the price.</summary>
    public decimal? AgreedPrice { get; init; }

    /// <summary>Whether the broker may change the listing now (only while Represented).</summary>
    public required bool CanEdit { get; init; }

    public DateTimeOffset? RepresentedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>The images in gallery order; the cover has <c>isCover: true</c>.</summary>
    public required IReadOnlyList<PropertyImageResponse> Images { get; init; }

    /// <summary>The broker's view of a property.</summary>
    public static BrokerPropertyResponse From(RealEstateProperty property) => new()
    {
        Id = property.Id,
        Status = property.Status,
        Title = property.Title,
        Description = property.Description,
        Type = property.Type,
        City = property.City,
        Municipality = property.Municipality,
        Address = property.Address,
        AreaM2 = property.AreaM2,
        Rooms = property.Rooms,
        Floor = property.Floor,
        TotalFloors = property.TotalFloors,
        YearBuilt = property.YearBuilt,
        Heating = property.Heating,
        Condition = property.Condition,
        IsFurnished = property.IsFurnished,
        HasElevator = property.HasElevator,
        HasTerrace = property.HasTerrace,
        HasParking = property.HasParking,
        IsRegistered = property.IsRegistered,
        AgreedPrice = property.AgreedPrice,
        CanEdit = property.Status == PropertyStatus.Represented,
        RepresentedAt = property.RepresentedAt,
        UpdatedAt = property.UpdatedAt,
        Images = PropertyImageResponse.ListFrom(property),
    };
}
