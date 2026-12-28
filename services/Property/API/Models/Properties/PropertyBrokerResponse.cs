using Property.App.DTOs;
using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.Api.Models.Properties;

/// <summary>Property as its broker sees it. It never has the id or the expected price of the seller.</summary>
public sealed class PropertyBrokerResponse
{
    /// <summary>Property id.</summary>
    public required Guid Id { get; init; }

    /// <summary>Status of the property.</summary>
    public required PropertyStatus Status { get; init; }

    /// <summary>Title of the listing.</summary>
    public required string Title { get; init; }

    /// <summary>Description of the listing.</summary>
    public required string Description { get; init; }

    /// <summary>Type of the property.</summary>
    public required PropertyType Type { get; init; }

    /// <summary>City.</summary>
    public required string City { get; init; }

    /// <summary>Municipality.</summary>
    public required string Municipality { get; init; }

    /// <summary>Street and number.</summary>
    public required string Address { get; init; }

    /// <summary>Area in square metres.</summary>
    public required decimal AreaM2 { get; init; }

    /// <summary>Number of rooms.</summary>
    public decimal? Rooms { get; init; }

    /// <summary>Floor of the property.</summary>
    public int? Floor { get; init; }

    /// <summary>Number of floors in the building.</summary>
    public int? TotalFloors { get; init; }

    /// <summary>Year of construction.</summary>
    public int? YearBuilt { get; init; }

    /// <summary>Type of heating.</summary>
    public HeatingType? Heating { get; init; }

    /// <summary>Condition of the property.</summary>
    public PropertyCondition? Condition { get; init; }

    /// <summary>True when it is furnished.</summary>
    public required bool IsFurnished { get; init; }

    /// <summary>True when the building has an elevator.</summary>
    public required bool HasElevator { get; init; }

    /// <summary>True when it has a terrace.</summary>
    public required bool HasTerrace { get; init; }

    /// <summary>True when it has parking.</summary>
    public required bool HasParking { get; init; }

    /// <summary>True when it is in the land register.</summary>
    public required bool IsRegistered { get; init; }

    /// <summary>Price from the contract.</summary>
    public decimal? AgreedPrice { get; init; }

    /// <summary>True while the broker can change the listing.</summary>
    public required bool CanEdit { get; init; }

    /// <summary>Time of the contract (UTC).</summary>
    public DateTimeOffset? RepresentedAt { get; init; }

    /// <summary>Time of the last change (UTC).</summary>
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Images in gallery order.</summary>
    public required IReadOnlyList<PropertyImageResponse> Images { get; init; }

    /// <summary>The badge "Cadastre checked": the broker checked the cadastre and the owner is the seller or a power of attorney is there.</summary>
    public required bool CadastreVerified { get; init; }

    /// <summary>Creates the response from a property.</summary>
    public static PropertyBrokerResponse FromProperty(RealEstateProperty property)
    {
        return new PropertyBrokerResponse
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
            CadastreVerified = property.IsCadastreVerified,
            RepresentedAt = property.RepresentedAt,
            UpdatedAt = property.UpdatedAt,
            Images = PropertyImageResponse.ListFrom(property),
        };
    }
}
