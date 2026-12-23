using Property.Core.Enums;
using Property.Core.Exceptions;

namespace Property.Core.Entities;

/// <summary>
/// A property for sale. Named <c>RealEstateProperty</c> because <c>Property</c> is the root namespace.
/// The details can only change through <see cref="Create"/> and <see cref="UpdateDetails"/>, which check the rules,
/// and the status only through the transition methods, which check the order of the statuses.
/// </summary>
public sealed class RealEstateProperty
{
    // For EF Core.
    private RealEstateProperty()
    {
        Title = Description = City = Municipality = Address = string.Empty;
    }

    /// <summary>Id.</summary>
    public Guid Id { get; private set; }

    /// <summary>The seller who owns it (<c>sub</c> from the token). Private: never in a public answer.</summary>
    public Guid SellerId { get; private set; }

    /// <summary>Where it is in the sale.</summary>
    public PropertyStatus Status { get; private set; }

    /// <summary>The broker with a signed contract; set when the status becomes <see cref="PropertyStatus.Represented"/>.</summary>
    public Guid? RepresentingBrokerId { get; private set; }

    /// <summary>The price from the accepted broker offer, in EUR. Public once the property is represented.</summary>
    public decimal? AgreedPrice { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Title"/>
    public string Title { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Description"/>
    public string Description { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Type"/>
    public PropertyType Type { get; private set; }

    /// <inheritdoc cref="PropertyDetails.City"/>
    public string City { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Municipality"/>
    public string Municipality { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Address"/>
    public string Address { get; private set; }

    /// <inheritdoc cref="PropertyDetails.AreaM2"/>
    public decimal AreaM2 { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Rooms"/>
    public decimal? Rooms { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Floor"/>
    public int? Floor { get; private set; }

    /// <inheritdoc cref="PropertyDetails.TotalFloors"/>
    public int? TotalFloors { get; private set; }

    /// <inheritdoc cref="PropertyDetails.YearBuilt"/>
    public int? YearBuilt { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Heating"/>
    public HeatingType? Heating { get; private set; }

    /// <inheritdoc cref="PropertyDetails.Condition"/>
    public PropertyCondition? Condition { get; private set; }

    /// <inheritdoc cref="PropertyDetails.IsFurnished"/>
    public bool IsFurnished { get; private set; }

    /// <inheritdoc cref="PropertyDetails.HasElevator"/>
    public bool HasElevator { get; private set; }

    /// <inheritdoc cref="PropertyDetails.HasTerrace"/>
    public bool HasTerrace { get; private set; }

    /// <inheritdoc cref="PropertyDetails.HasParking"/>
    public bool HasParking { get; private set; }

    /// <inheritdoc cref="PropertyDetails.IsRegistered"/>
    public bool IsRegistered { get; private set; }

    /// <inheritdoc cref="PropertyDetails.ExpectedPrice"/>
    public decimal ExpectedPrice { get; private set; }

    /// <summary>When it was created (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When it last changed (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>When it was opened for brokers.</summary>
    public DateTimeOffset? OpenedForBrokersAt { get; private set; }

    /// <summary>When the representation contract was signed.</summary>
    public DateTimeOffset? RepresentedAt { get; private set; }

    /// <summary>When the latest auction opened.</summary>
    public DateTimeOffset? ListedAt { get; private set; }

    /// <summary>When the sale was confirmed.</summary>
    public DateTimeOffset? SoldAt { get; private set; }

    /// <summary>A new property in <see cref="PropertyStatus.Draft"/>.</summary>
    /// <exception cref="BusinessRuleViolationException">The details break a rule.</exception>
    public static RealEstateProperty Create(Guid sellerId, PropertyDetails details, DateTimeOffset now)
    {
        if (sellerId == Guid.Empty)
        {
            throw new ArgumentException("Seller id is required.", nameof(sellerId));
        }

        var property = new RealEstateProperty
        {
            Id = Guid.CreateVersion7(now),
            SellerId = sellerId,
            Status = PropertyStatus.Draft,
            CreatedAt = now,
        };
        property.Apply(details, now);

        return property;
    }

    /// <summary>Replaces the details. Allowed only while <see cref="PropertyStatus.Draft"/>.</summary>
    /// <exception cref="PropertyStatusConflictException">The property is no longer a draft.</exception>
    /// <exception cref="BusinessRuleViolationException">The details break a rule.</exception>
    public void UpdateDetails(PropertyDetails details, DateTimeOffset now)
    {
        RequireStatus(PropertyStatus.Draft, "change the details");
        Apply(details, now);
    }

    /// <summary>Whether this seller owns the property.</summary>
    public bool IsOwnedBy(Guid sellerId) => sellerId != Guid.Empty && SellerId == sellerId;

    /// <summary>
    /// Checks that the property may be deleted: only a draft, because from OpenForBrokers on
    /// brokers and later buyers depend on it.
    /// </summary>
    /// <exception cref="PropertyStatusConflictException">The property is no longer a draft.</exception>
    public void EnsureCanBeDeleted() => RequireStatus(PropertyStatus.Draft, "delete the property");

    /// <summary>Draft → OpenForBrokers: brokers can now send offers.</summary>
    public void OpenForBrokers(DateTimeOffset now)
    {
        RequireStatus(PropertyStatus.Draft, "open the property for brokers");
        Status = PropertyStatus.OpenForBrokers;
        OpenedForBrokersAt = UpdatedAt = now;
    }

    /// <summary>OpenForBrokers → Represented: the contract with the broker is signed.</summary>
    /// <param name="brokerId">The broker who now manages the listing.</param>
    /// <param name="agreedPrice">The price from the accepted offer, in EUR.</param>
    /// <param name="now">Current time.</param>
    public void AssignBroker(Guid brokerId, decimal agreedPrice, DateTimeOffset now)
    {
        if (brokerId == Guid.Empty)
        {
            throw new ArgumentException("Broker id is required.", nameof(brokerId));
        }

        if (agreedPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(agreedPrice), "Agreed price must be more than 0.");
        }

        RequireStatus(PropertyStatus.OpenForBrokers, "assign a broker");
        Status = PropertyStatus.Represented;
        RepresentingBrokerId = brokerId;
        AgreedPrice = agreedPrice;
        RepresentedAt = UpdatedAt = now;
    }

    /// <summary>Represented → Listed: the broker opened an auction.</summary>
    public void MarkListed(DateTimeOffset now)
    {
        RequireStatus(PropertyStatus.Represented, "list the property");
        Status = PropertyStatus.Listed;
        ListedAt = UpdatedAt = now;
    }

    /// <summary>Listed → Sold: the sale is confirmed.</summary>
    public void MarkSold(DateTimeOffset now)
    {
        RequireStatus(PropertyStatus.Listed, "mark the property sold");
        Status = PropertyStatus.Sold;
        SoldAt = UpdatedAt = now;
    }

    /// <summary>Listed → Represented: the sale failed; the broker can open a new auction.</summary>
    public void ReturnToBroker(DateTimeOffset now)
    {
        RequireStatus(PropertyStatus.Listed, "return the property to the broker");
        Status = PropertyStatus.Represented;
        UpdatedAt = now;
    }

    private void RequireStatus(PropertyStatus required, string action)
    {
        if (Status != required)
        {
            throw new PropertyStatusConflictException(action, Status);
        }
    }

    private void Apply(PropertyDetails details, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(details);

        var errors = details.Validate(now.Year);
        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }

        var valid = details.Normalized();
        Title = valid.Title;
        Description = valid.Description;
        Type = valid.Type;
        City = valid.City;
        Municipality = valid.Municipality;
        Address = valid.Address;
        AreaM2 = valid.AreaM2;
        Rooms = valid.Rooms;
        Floor = valid.Floor;
        TotalFloors = valid.TotalFloors;
        YearBuilt = valid.YearBuilt;
        Heating = valid.Heating;
        Condition = valid.Condition;
        IsFurnished = valid.IsFurnished;
        HasElevator = valid.HasElevator;
        HasTerrace = valid.HasTerrace;
        HasParking = valid.HasParking;
        IsRegistered = valid.IsRegistered;
        ExpectedPrice = valid.ExpectedPrice;
        UpdatedAt = now;
    }
}
