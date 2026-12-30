using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.App.DTOs;

/// <summary>
/// One property as everyone sees it (the detail page). Public: never the seller's id or name, the exact address
/// or the seller's expected price; a test checks that these never appear.
/// </summary>
public sealed class PublicPropertyResponse
{
    public required Guid Id { get; init; }
    public required PropertyStatus Status { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required PropertyType Type { get; init; }
    public required string City { get; init; }
    public required string Municipality { get; init; }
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

    /// <summary>The public price in EUR (from the accepted broker offer); none while open for brokers.</summary>
    public decimal? Price { get; init; }

    /// <summary>The broker who represents the property; buyers deal with the broker, never with the seller.</summary>
    public Guid? BrokerId { get; init; }

    /// <summary>The gallery in order; the cover has <c>isCover: true</c>.</summary>
    public required IReadOnlyList<PropertyImageResponse> Images { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>The badge "Cadastre checked": the broker checked the cadastre and the owner is the seller or a power of attorney is there.</summary>
    public required bool CadastreVerified { get; init; }

    public static PublicPropertyResponse From(RealEstateProperty property) => new()
    {
        Id = property.Id,
        Status = property.Status,
        Title = property.Title,
        Description = property.Description,
        Type = property.Type,
        City = property.City,
        Municipality = property.Municipality,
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
        Price = property.AgreedPrice,
        CadastreVerified = property.IsCadastreVerified,
        BrokerId = property.RepresentingBrokerId,
        Images = PropertyImageResponse.ListFrom(property),
        CreatedAt = property.CreatedAt,
    };
}
