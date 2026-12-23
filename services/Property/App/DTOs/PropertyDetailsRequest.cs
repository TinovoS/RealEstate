using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Exceptions;

namespace Property.App.DTOs;

/// <summary>
/// The body of "create" and "change" (<c>POST /properties</c>, <c>PUT /properties/{id}</c>).
/// Everything is optional here so that a missing field comes back as a clear error for that field
/// instead of a generic "the body is invalid"; the rules are in <see cref="PropertyDetails.Validate"/>.
/// Enums are sent as text, e.g. <c>"type": "Apartment"</c>.
/// </summary>
public sealed record PropertyDetailsRequest
{
    /// <inheritdoc cref="PropertyDetails.Title"/>
    public string? Title { get; init; }

    /// <inheritdoc cref="PropertyDetails.Description"/>
    public string? Description { get; init; }

    /// <inheritdoc cref="PropertyDetails.Type"/>
    public PropertyType? Type { get; init; }

    /// <inheritdoc cref="PropertyDetails.City"/>
    public string? City { get; init; }

    /// <inheritdoc cref="PropertyDetails.Municipality"/>
    public string? Municipality { get; init; }

    /// <inheritdoc cref="PropertyDetails.Address"/>
    public string? Address { get; init; }

    /// <inheritdoc cref="PropertyDetails.AreaM2"/>
    public decimal? AreaM2 { get; init; }

    /// <inheritdoc cref="PropertyDetails.Rooms"/>
    public decimal? Rooms { get; init; }

    /// <inheritdoc cref="PropertyDetails.Floor"/>
    public int? Floor { get; init; }

    /// <inheritdoc cref="PropertyDetails.TotalFloors"/>
    public int? TotalFloors { get; init; }

    /// <inheritdoc cref="PropertyDetails.YearBuilt"/>
    public int? YearBuilt { get; init; }

    /// <inheritdoc cref="PropertyDetails.Heating"/>
    public HeatingType? Heating { get; init; }

    /// <inheritdoc cref="PropertyDetails.Condition"/>
    public PropertyCondition? Condition { get; init; }

    /// <inheritdoc cref="PropertyDetails.IsFurnished"/>
    public bool IsFurnished { get; init; }

    /// <inheritdoc cref="PropertyDetails.HasElevator"/>
    public bool HasElevator { get; init; }

    /// <inheritdoc cref="PropertyDetails.HasTerrace"/>
    public bool HasTerrace { get; init; }

    /// <inheritdoc cref="PropertyDetails.HasParking"/>
    public bool HasParking { get; init; }

    /// <inheritdoc cref="PropertyDetails.IsRegistered"/>
    public bool IsRegistered { get; init; }

    /// <inheritdoc cref="PropertyDetails.ExpectedPrice"/>
    public decimal? ExpectedPrice { get; init; }

    /// <summary>The domain details.</summary>
    /// <exception cref="BusinessRuleViolationException">Type, area or expected price is missing.</exception>
    public PropertyDetails ToDetails()
    {
        var missing = new Dictionary<string, string[]>();

        if (Type is null)
        {
            missing[nameof(Type)] = ["Type is required."];
        }

        if (AreaM2 is null)
        {
            missing[nameof(AreaM2)] = ["Area is required."];
        }

        if (ExpectedPrice is null)
        {
            missing[nameof(ExpectedPrice)] = ["Expected price is required."];
        }

        if (missing.Count > 0)
        {
            throw new BusinessRuleViolationException(missing);
        }

        return new PropertyDetails
        {
            Title = Title ?? string.Empty,
            Description = Description ?? string.Empty,
            Type = Type!.Value,
            City = City ?? string.Empty,
            Municipality = Municipality ?? string.Empty,
            Address = Address ?? string.Empty,
            AreaM2 = AreaM2!.Value,
            Rooms = Rooms,
            Floor = Floor,
            TotalFloors = TotalFloors,
            YearBuilt = YearBuilt,
            Heating = Heating,
            Condition = Condition,
            IsFurnished = IsFurnished,
            HasElevator = HasElevator,
            HasTerrace = HasTerrace,
            HasParking = HasParking,
            IsRegistered = IsRegistered,
            ExpectedPrice = ExpectedPrice!.Value,
        };
    }
}
