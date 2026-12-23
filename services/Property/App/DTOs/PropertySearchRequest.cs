using Property.Core.Enums;
using Property.Core.Search;

namespace Property.App.DTOs;

/// <summary>
/// Filters of a property list, from the query string, e.g. <c>?city=Beograd&amp;type=Apartment&amp;minRooms=2&amp;page=2</c>.
/// Every filter is optional; pages have 20 items.
/// </summary>
public sealed record PropertySearchRequest
{
    /// <summary>City, exact name, case ignored.</summary>
    public string? City { get; init; }

    /// <summary>Municipality, exact name, case ignored.</summary>
    public string? Municipality { get; init; }

    /// <summary><c>Apartment</c>, <c>House</c>, <c>Commercial</c> or <c>Land</c>.</summary>
    public PropertyType? Type { get; init; }

    /// <summary>Lowest price in EUR; only properties with a price match.</summary>
    public decimal? MinPrice { get; init; }

    /// <summary>Highest price in EUR.</summary>
    public decimal? MaxPrice { get; init; }

    public decimal? MinAreaM2 { get; init; }

    public decimal? MaxAreaM2 { get; init; }

    public decimal? MinRooms { get; init; }

    public decimal? MaxRooms { get; init; }

    /// <summary><c>Newest</c> (default), <c>PriceLowToHigh</c>, <c>PriceHighToLow</c> or <c>LargestArea</c>.</summary>
    public PropertySort? Sort { get; init; }

    /// <summary>Page number, from 1 (default 1).</summary>
    public int? Page { get; init; }

    /// <summary>The criteria for these statuses.</summary>
    public PropertySearchCriteria ToCriteria(IReadOnlyCollection<PropertyStatus> statuses) => new()
    {
        Statuses = statuses,
        City = City,
        Municipality = Municipality,
        Type = Type,
        MinPrice = MinPrice,
        MaxPrice = MaxPrice,
        MinAreaM2 = MinAreaM2,
        MaxAreaM2 = MaxAreaM2,
        MinRooms = MinRooms,
        MaxRooms = MaxRooms,
        Sort = Sort ?? PropertySort.Newest,
        Page = Page ?? 1,
    };
}
