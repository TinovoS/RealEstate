using System.Linq.Expressions;
using Property.Core.Entities;
using Property.Core.Enums;

namespace Property.Core.Search;

/// <summary>
/// What to look for in a property list. The filter and the order are written once here as LINQ, so the database
/// (EF Core turns them into SQL) and the in-memory test repository use exactly the same rules.
/// </summary>
public sealed record PropertySearchCriteria
{
    /// <summary>Items per page (ticket PR-5: pages of 20).</summary>
    public const int PageSize = 20;

    /// <summary>Which statuses are in the list. Set by the App layer, never by the caller.</summary>
    public required IReadOnlyCollection<PropertyStatus> Statuses { get; init; }

    /// <summary>City, exact name, case ignored.</summary>
    public string? City { get; init; }

    /// <summary>Municipality, exact name, case ignored.</summary>
    public string? Municipality { get; init; }

    public PropertyType? Type { get; init; }

    /// <summary>Lowest public price (EUR). Only properties with a price match a price filter.</summary>
    public decimal? MinPrice { get; init; }

    /// <summary>Highest public price (EUR).</summary>
    public decimal? MaxPrice { get; init; }

    public decimal? MinAreaM2 { get; init; }

    public decimal? MaxAreaM2 { get; init; }

    public decimal? MinRooms { get; init; }

    public decimal? MaxRooms { get; init; }

    public PropertySort Sort { get; init; } = PropertySort.Newest;

    /// <summary>Page number, from 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>How many items to skip for <see cref="Page"/>.</summary>
    public int Skip => (Page - 1) * PageSize;

    /// <summary>Checks the values the caller sent; returns the errors by field, empty when valid.</summary>
    public IReadOnlyDictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (Page < 1)
        {
            errors[nameof(Page)] = ["Page must be 1 or more."];
        }

        CheckRange(MinPrice, MaxPrice, nameof(MinPrice), nameof(MaxPrice), errors);
        CheckRange(MinAreaM2, MaxAreaM2, nameof(MinAreaM2), nameof(MaxAreaM2), errors);
        CheckRange(MinRooms, MaxRooms, nameof(MinRooms), nameof(MaxRooms), errors);

        if (Type is { } type && !Enum.IsDefined(type))
        {
            errors[nameof(Type)] = ["Choose a valid property type."];
        }

        if (!Enum.IsDefined(Sort))
        {
            errors[nameof(Sort)] = ["Choose a valid sort order."];
        }

        return errors;
    }

    /// <summary>The filter as an expression that EF Core can translate to SQL.</summary>
    public Expression<Func<RealEstateProperty, bool>> ToFilter()
    {
        // Copy everything into locals, so the expression has plain values (SQL parameters), not this record.
        var statuses = Statuses.ToList();
        var city = City?.Trim().ToLower();
        var municipality = Municipality?.Trim().ToLower();
        var type = Type;
        var (minPrice, maxPrice) = (MinPrice, MaxPrice);
        var (minArea, maxArea) = (MinAreaM2, MaxAreaM2);
        var (minRooms, maxRooms) = (MinRooms, MaxRooms);

        return property =>
            statuses.Contains(property.Status)
            && (city == null || city == "" || property.City.ToLower() == city)
            && (municipality == null || municipality == "" || property.Municipality.ToLower() == municipality)
            && (type == null || property.Type == type)
            && (minPrice == null || property.AgreedPrice >= minPrice)
            && (maxPrice == null || property.AgreedPrice <= maxPrice)
            && (minArea == null || property.AreaM2 >= minArea)
            && (maxArea == null || property.AreaM2 <= maxArea)
            && (minRooms == null || property.Rooms >= minRooms)
            && (maxRooms == null || property.Rooms <= maxRooms);
    }

    /// <summary>Puts the list in the chosen order; the id breaks ties, so pages never overlap.</summary>
    public IOrderedQueryable<RealEstateProperty> ApplyOrder(IQueryable<RealEstateProperty> query) => Sort switch
    {
        PropertySort.PriceLowToHigh => query
            .OrderBy(p => p.AgreedPrice == null).ThenBy(p => p.AgreedPrice).ThenBy(p => p.Id),
        PropertySort.PriceHighToLow => query
            .OrderBy(p => p.AgreedPrice == null).ThenByDescending(p => p.AgreedPrice).ThenBy(p => p.Id),
        PropertySort.LargestArea => query
            .OrderByDescending(p => p.AreaM2).ThenBy(p => p.Id),
        _ => query
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
    };

    private static void CheckRange(decimal? min, decimal? max, string minField, string maxField, Dictionary<string, string[]> errors)
    {
        if (min < 0)
        {
            errors[minField] = ["Must be 0 or more."];
        }

        if (max < 0)
        {
            errors[maxField] = ["Must be 0 or more."];
        }

        if (min is { } low && max is { } high && low > high)
        {
            errors[maxField] = [$"{maxField} must not be lower than {minField}."];
        }
    }
}
