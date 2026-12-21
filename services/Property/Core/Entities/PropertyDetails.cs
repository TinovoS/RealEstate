using Property.Core.Enums;

namespace Property.Core.Entities;

/// <summary>
/// Everything the seller fills in about a property. <see cref="Validate"/> checks the rules;
/// <see cref="RealEstateProperty"/> accepts details only after that check.
/// </summary>
public sealed record PropertyDetails
{
    /// <summary>Shortest allowed title.</summary>
    public const int MinTitleLength = 5;

    /// <summary>Longest allowed title.</summary>
    public const int MaxTitleLength = 120;

    /// <summary>Shortest allowed description.</summary>
    public const int MinDescriptionLength = 20;

    /// <summary>Longest allowed description.</summary>
    public const int MaxDescriptionLength = 4000;

    /// <summary>Longest allowed city or municipality name.</summary>
    public const int MaxPlaceLength = 100;

    /// <summary>Longest allowed street address.</summary>
    public const int MaxAddressLength = 200;

    /// <summary>Largest allowed area in square meters (land can be large).</summary>
    public const decimal MaxAreaM2 = 1_000_000m;

    /// <summary>Most rooms.</summary>
    public const decimal MaxRooms = 50m;

    /// <summary>Lowest floor: -2 is the second basement level, 0 the ground floor.</summary>
    public const int MinFloor = -2;

    /// <summary>Highest floor and most floors in a building.</summary>
    public const int MaxFloor = 200;

    /// <summary>Oldest allowed year of construction.</summary>
    public const int MinYearBuilt = 1800;

    /// <summary>How many years ahead a building under construction may be finished.</summary>
    public const int MaxYearsAhead = 5;

    /// <summary>Highest allowed price in EUR.</summary>
    public const decimal MaxPrice = 1_000_000_000m;

    // Basic

    /// <summary>Short title of the listing.</summary>
    public required string Title { get; init; }

    /// <summary>Free text description.</summary>
    public required string Description { get; init; }

    /// <summary>Apartment, house, commercial space or land.</summary>
    public required PropertyType Type { get; init; }

    // Location

    /// <summary>City (public).</summary>
    public required string City { get; init; }

    /// <summary>Municipality or part of the city (public).</summary>
    public required string Municipality { get; init; }

    /// <summary>Exact street address. Private: never in a public answer.</summary>
    public required string Address { get; init; }

    // Space

    /// <summary>Area in square meters.</summary>
    public required decimal AreaM2 { get; init; }

    /// <summary>Number of rooms in steps of 0.5 (2.5 = "dvoiposoban"). Required for apartments and houses, none for land.</summary>
    public decimal? Rooms { get; init; }

    /// <summary>Floor (0 = ground floor). Required for apartments, none for houses and land.</summary>
    public int? Floor { get; init; }

    /// <summary>Floors in the building (for a house: its floors). Required for apartments, none for land.</summary>
    public int? TotalFloors { get; init; }

    /// <summary>Year of construction. None for land.</summary>
    public int? YearBuilt { get; init; }

    // Condition and equipment

    /// <summary>Heating. Required for buildings, none for land.</summary>
    public HeatingType? Heating { get; init; }

    /// <summary>Condition. Required for buildings, none for land.</summary>
    public PropertyCondition? Condition { get; init; }

    /// <summary>Furnished.</summary>
    public bool IsFurnished { get; init; }

    /// <summary>The building has an elevator.</summary>
    public bool HasElevator { get; init; }

    /// <summary>Has a terrace or balcony.</summary>
    public bool HasTerrace { get; init; }

    /// <summary>Has a parking space or garage.</summary>
    public bool HasParking { get; init; }

    // Legal

    /// <summary>Registered in the cadastre ("uknjiženo").</summary>
    public bool IsRegistered { get; init; }

    // Price

    /// <summary>The price the seller expects, in EUR. Private: only the seller sees it.</summary>
    public required decimal ExpectedPrice { get; init; }

    /// <summary>The same details with the text fields trimmed.</summary>
    public PropertyDetails Normalized() => this with
    {
        Title = Title?.Trim() ?? string.Empty,
        Description = Description?.Trim() ?? string.Empty,
        City = City?.Trim() ?? string.Empty,
        Municipality = Municipality?.Trim() ?? string.Empty,
        Address = Address?.Trim() ?? string.Empty,
    };

    /// <summary>Checks every rule and returns the errors by field; empty when the details are valid.</summary>
    /// <param name="currentYear">This year, for the year of construction.</param>
    public IReadOnlyDictionary<string, string[]> Validate(int currentYear)
    {
        var details = Normalized();
        var errors = new Dictionary<string, List<string>>();

        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list))
            {
                errors[field] = list = [];
            }

            list.Add(message);
        }

        CheckText(details.Title, nameof(Title), MinTitleLength, MaxTitleLength, Add);
        CheckText(details.Description, nameof(Description), MinDescriptionLength, MaxDescriptionLength, Add);
        CheckText(details.City, nameof(City), 2, MaxPlaceLength, Add);
        CheckText(details.Municipality, nameof(Municipality), 2, MaxPlaceLength, Add);
        CheckText(details.Address, nameof(Address), 3, MaxAddressLength, Add);

        if (!Enum.IsDefined(details.Type))
        {
            Add(nameof(Type), "Choose a valid property type.");
        }

        if (details.AreaM2 <= 0 || details.AreaM2 > MaxAreaM2)
        {
            Add(nameof(AreaM2), $"Area must be more than 0 and at most {MaxAreaM2:0} m².");
        }

        if (details.ExpectedPrice <= 0 || details.ExpectedPrice > MaxPrice)
        {
            Add(nameof(ExpectedPrice), $"Expected price must be more than 0 and at most {MaxPrice:0} EUR.");
        }

        if (details.Rooms is { } rooms && (rooms < 0.5m || rooms > MaxRooms || rooms % 0.5m != 0))
        {
            Add(nameof(Rooms), $"Rooms must be between 0.5 and {MaxRooms:0}, in steps of 0.5.");
        }

        if (details.Floor is { } floor && (floor < MinFloor || floor > MaxFloor))
        {
            Add(nameof(Floor), $"Floor must be between {MinFloor} and {MaxFloor}.");
        }

        if (details.TotalFloors is { } totalFloors && (totalFloors < 1 || totalFloors > MaxFloor))
        {
            Add(nameof(TotalFloors), $"Total floors must be between 1 and {MaxFloor}.");
        }

        if (details.Floor is { } f && details.TotalFloors is { } t && f > t)
        {
            Add(nameof(Floor), "Floor cannot be higher than the total floors.");
        }

        if (details.YearBuilt is { } year && (year < MinYearBuilt || year > currentYear + MaxYearsAhead))
        {
            Add(nameof(YearBuilt), $"Year built must be between {MinYearBuilt} and {currentYear + MaxYearsAhead}.");
        }

        if (details.Heating is { } heating && !Enum.IsDefined(heating))
        {
            Add(nameof(Heating), "Choose a valid heating type.");
        }

        if (details.Condition is { } condition && !Enum.IsDefined(condition))
        {
            Add(nameof(Condition), "Choose a valid condition.");
        }

        CheckFieldsForType(details, Add);

        return errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
    }

    // Which fields a type needs and which it must not have.
    private static void CheckFieldsForType(PropertyDetails details, Action<string, string> add)
    {
        switch (details.Type)
        {
            case PropertyType.Land:
                MustBeEmpty(details.Rooms, nameof(Rooms), "Land has no rooms.", add);
                MustBeEmpty(details.Floor, nameof(Floor), "Land has no floor.", add);
                MustBeEmpty(details.TotalFloors, nameof(TotalFloors), "Land has no floors.", add);
                MustBeEmpty(details.YearBuilt, nameof(YearBuilt), "Land has no year of construction.", add);
                MustBeEmpty(details.Heating, nameof(Heating), "Land has no heating.", add);
                MustBeEmpty(details.Condition, nameof(Condition), "Land has no building condition.", add);
                break;

            case PropertyType.Apartment:
                MustBeSet(details.Rooms, nameof(Rooms), "Enter the number of rooms.", add);
                MustBeSet(details.Floor, nameof(Floor), "Enter the floor.", add);
                MustBeSet(details.TotalFloors, nameof(TotalFloors), "Enter the total floors of the building.", add);
                MustBeBuilding(details, add);
                break;

            case PropertyType.House:
                MustBeSet(details.Rooms, nameof(Rooms), "Enter the number of rooms.", add);
                MustBeEmpty(details.Floor, nameof(Floor), "A house has no floor; use total floors.", add);
                MustBeBuilding(details, add);
                break;

            case PropertyType.Commercial:
                MustBeBuilding(details, add);
                break;
        }
    }

    private static void MustBeBuilding(PropertyDetails details, Action<string, string> add)
    {
        MustBeSet(details.Heating, nameof(Heating), "Choose the heating.", add);
        MustBeSet(details.Condition, nameof(Condition), "Choose the condition.", add);
    }

    private static void MustBeSet<T>(T? value, string field, string message, Action<string, string> add)
        where T : struct
    {
        if (value is null)
        {
            add(field, message);
        }
    }

    private static void MustBeEmpty<T>(T? value, string field, string message, Action<string, string> add)
        where T : struct
    {
        if (value is not null)
        {
            add(field, message);
        }
    }

    private static void CheckText(string value, string field, int min, int max, Action<string, string> add)
    {
        if (value.Length == 0)
        {
            add(field, $"{field} is required.");
        }
        else if (value.Length < min || value.Length > max)
        {
            add(field, $"{field} must have between {min} and {max} characters.");
        }
    }
}
