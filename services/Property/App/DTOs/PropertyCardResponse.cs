using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.App.DTOs;

/// <summary>
/// A property in a list (a card). Public: never the seller, the address or the seller's expected price.
/// </summary>
public sealed class PropertyCardResponse
{
    public required Guid Id { get; init; }
    public required PropertyStatus Status { get; init; }
    public required string Title { get; init; }
    public required PropertyType Type { get; init; }
    public required string City { get; init; }
    public required string Municipality { get; init; }
    public required decimal AreaM2 { get; init; }
    public decimal? Rooms { get; init; }
    public int? Floor { get; init; }
    public int? TotalFloors { get; init; }

    /// <summary>The public price in EUR (from the accepted broker offer); none while open for brokers.</summary>
    public decimal? Price { get; init; }

    /// <summary>The cover image, relative to the API base; none when the property has no images.</summary>
    public string? CoverImageUrl { get; init; }

    public required int ImageCount { get; init; }

    /// <summary>The badge "Cadastre checked": the broker checked the cadastre and the owner is the seller or a power of attorney is there.</summary>
    public required bool CadastreVerified { get; init; }

    public static PropertyCardResponse From(RealEstateProperty property)
    {
        var cover = property.Images.FirstOrDefault(image => image.IsCover);

        return new PropertyCardResponse
        {
            Id = property.Id,
            Status = property.Status,
            Title = property.Title,
            Type = property.Type,
            City = property.City,
            Municipality = property.Municipality,
            AreaM2 = property.AreaM2,
            Rooms = property.Rooms,
            Floor = property.Floor,
            TotalFloors = property.TotalFloors,
            Price = property.AgreedPrice,
            CadastreVerified = property.IsCadastreVerified,
            CoverImageUrl = cover is null ? null : PropertyImageResponse.UrlFor(property.Id, cover.Id),
            ImageCount = property.Images.Count,
        };
    }
}
