using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.App.DTOs;

/// <summary>
/// A property as its seller sees it: with the private fields (address, expected price).
/// Only for the owner; public answers (PR-5) use a different DTO without them.
/// </summary>
public sealed class SellerPropertyResponse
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
    public required decimal ExpectedPrice { get; init; }

    /// <summary>The price from the accepted broker offer, once a broker represents the property.</summary>
    public decimal? AgreedPrice { get; init; }

    /// <summary>The broker who represents the property, once the contract is signed.</summary>
    public Guid? RepresentingBrokerId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    public DateTimeOffset? OpenedForBrokersAt { get; init; }

    /// <summary>The images in gallery order; the cover has <c>isCover: true</c>.</summary>
    public required IReadOnlyList<PropertyImageResponse> Images { get; init; }

    /// <summary>The badge "Cadastre checked": the broker checked the cadastre and the owner is the seller or a power of attorney is there.</summary>
    public required bool CadastreVerified { get; init; }

    /// <summary>The seller's view of a property.</summary>
    public static SellerPropertyResponse From(RealEstateProperty property) => new()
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
        ExpectedPrice = property.ExpectedPrice,
        AgreedPrice = property.AgreedPrice,
        RepresentingBrokerId = property.RepresentingBrokerId,
        CadastreVerified = property.IsCadastreVerified,
        CreatedAt = property.CreatedAt,
        UpdatedAt = property.UpdatedAt,
        OpenedForBrokersAt = property.OpenedForBrokersAt,
        Images = PropertyImageResponse.ListFrom(property),
    };
}
