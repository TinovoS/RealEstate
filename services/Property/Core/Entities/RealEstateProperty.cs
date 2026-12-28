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

    /// <summary>
    /// The representing broker changes the listing. Allowed only while <see cref="PropertyStatus.Represented"/>.
    /// The seller's <see cref="ExpectedPrice"/> stays as it is, whatever <paramref name="details"/> says: it is private.
    /// </summary>
    /// <exception cref="PropertyStatusConflictException">The property is not represented (yet, or any more).</exception>
    /// <exception cref="BusinessRuleViolationException">The details break a rule.</exception>
    public void UpdateListing(PropertyDetails details, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(details);
        RequireStatus(PropertyStatus.Represented, "change the listing");
        Apply(details with { ExpectedPrice = ExpectedPrice }, now);
    }

    /// <summary>The broker's check in the cadastre; <c>null</c> until the broker records it. Private except <see cref="IsCadastreVerified"/>.</summary>
    public CadastreCheck? CadastreCheck { get; private set; }

    /// <summary>The public badge "Cadastre checked".</summary>
    public bool IsCadastreVerified => CadastreCheck?.IsVerified == true;

    /// <summary>The storage key of the power of attorney file, or <c>null</c> when there is none.</summary>
    public string? PowerOfAttorneyKey => CadastreCheck?.PowerOfAttorneyFileType is { } type
        ? $"{Id}/power-of-attorney.{DocumentFileRules.Extension(type)}"
        : null;

    /// <summary>
    /// The representing broker records the cadastre check, or corrects it. Only while Represented, like the listing.
    /// When the owner is the seller, a power of attorney is no longer needed and is removed.
    /// </summary>
    /// <returns>The storage key of a removed power of attorney file, so it can be deleted; otherwise <c>null</c>.</returns>
    /// <exception cref="PropertyStatusConflictException">Not the representing broker, or the property is not Represented.</exception>
    /// <exception cref="BusinessRuleViolationException">The details break a rule.</exception>
    public string? RecordCadastreCheck(Guid brokerId, CadastreCheckDetails details, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(details);
        RequireRepresentingBroker(brokerId, "record the cadastre check");

        var errors = details.Validate();
        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }

        var removedKey = details.OwnerMatchesSeller ? PowerOfAttorneyKey : null;

        if (CadastreCheck is null)
        {
            CadastreCheck = new CadastreCheck(details, now);
        }
        else
        {
            CadastreCheck.Update(details, now);
        }

        UpdatedAt = now;
        return removedKey;
    }

    /// <summary>The representing broker adds the power of attorney, or replaces it. Only while Represented.</summary>
    /// <returns>The storage key of the replaced file, or <c>null</c> when there was none.</returns>
    /// <exception cref="PropertyStatusConflictException">Not the representing broker, or the property is not Represented.</exception>
    /// <exception cref="BusinessRuleViolationException">No check yet, the owner is the seller, or the size is wrong.</exception>
    public string? AttachPowerOfAttorney(Guid brokerId, DocumentFileType fileType, long sizeBytes, DateTimeOffset now)
    {
        RequireRepresentingBroker(brokerId, "add the power of attorney");

        var problem = CadastreCheck switch
        {
            null => "Record the cadastre check first.",
            { OwnerMatchesSeller: true } => "The owner is the seller, so no power of attorney is needed.",
            _ when sizeBytes <= 0 || sizeBytes > DocumentFileRules.MaxSizeBytes =>
                $"A document must be larger than 0 and at most {DocumentFileRules.MaxSizeBytes / (1024 * 1024)} MB.",
            _ => null,
        };
        if (problem is not null)
        {
            throw new BusinessRuleViolationException(new Dictionary<string, string[]> { ["File"] = [problem] });
        }

        var previousKey = PowerOfAttorneyKey;
        CadastreCheck!.AttachPowerOfAttorney(fileType, sizeBytes, now);
        UpdatedAt = now;
        return previousKey;
    }

    /// <summary>The seller and the representing broker may see the cadastre check and the power of attorney.</summary>
    public bool CanSeeCadastreCheck(Guid userId) => IsOwnedBy(userId) || IsRepresentedBy(userId);

    private void RequireRepresentingBroker(Guid brokerId, string action)
    {
        if (Status != PropertyStatus.Represented || !IsRepresentedBy(brokerId))
        {
            throw new PropertyStatusConflictException(action, Status);
        }
    }

    private readonly List<PropertyImage> images = [];

    /// <summary>The images in gallery order.</summary>
    public IReadOnlyList<PropertyImage> Images => images.OrderBy(image => image.SortOrder).ToList();

    /// <summary>
    /// Adds an image at the end of the gallery. The first image becomes the cover. Only while Draft (the seller) or
    /// Represented (the broker; see <see cref="CanBeEditedBy"/>), and at most <see cref="ImageFileRules.MaxImagesPerProperty"/>.
    /// </summary>
    /// <exception cref="PropertyStatusConflictException">The property is neither a draft nor represented.</exception>
    /// <exception cref="BusinessRuleViolationException">The property already has the most images allowed, or the size is wrong.</exception>
    public PropertyImage AddImage(ImageFileType fileType, long sizeBytes, DateTimeOffset now)
    {
        RequireEditableStatus("add images");

        if (images.Count >= ImageFileRules.MaxImagesPerProperty)
        {
            throw new BusinessRuleViolationException(new Dictionary<string, string[]>
            {
                ["File"] = [$"A property can have at most {ImageFileRules.MaxImagesPerProperty} images."],
            });
        }

        if (sizeBytes <= 0 || sizeBytes > ImageFileRules.MaxSizeBytes)
        {
            throw new BusinessRuleViolationException(new Dictionary<string, string[]>
            {
                ["File"] = [$"An image must be larger than 0 and at most {ImageFileRules.MaxSizeBytes / (1024 * 1024)} MB."],
            });
        }

        var nextOrder = images.Count == 0 ? 0 : images.Max(image => image.SortOrder) + 1;
        var image = new PropertyImage(Id, fileType, sizeBytes, nextOrder, isCover: images.Count == 0, now);
        images.Add(image);

        // Touch the property row, so its xmin changes and two uploads at once cannot pass the limit together.
        UpdatedAt = now;
        return image;
    }

    /// <summary>Removes an image. If it was the cover, the first remaining image becomes the cover. Only while Draft or Represented.</summary>
    /// <returns>The removed image, so its file can be deleted.</returns>
    public PropertyImage RemoveImage(Guid imageId, DateTimeOffset now)
    {
        RequireEditableStatus("remove images");
        var image = FindImage(imageId);

        images.Remove(image);
        Renumber(Images);
        if (image.IsCover && images.Count > 0)
        {
            Images[0].IsCover = true;
        }

        UpdatedAt = now;
        return image;
    }

    /// <summary>Makes this image the cover. Only while Draft or Represented.</summary>
    public void SetCoverImage(Guid imageId, DateTimeOffset now)
    {
        RequireEditableStatus("change the cover image");
        var cover = FindImage(imageId);

        foreach (var image in images)
        {
            image.IsCover = image == cover;
        }

        UpdatedAt = now;
    }

    /// <summary>Puts the images in this order. The list must name every image of the property exactly once. Only while Draft or Represented.</summary>
    /// <exception cref="BusinessRuleViolationException">The list is not exactly the property's images.</exception>
    public void ReorderImages(IReadOnlyList<Guid> imageIds, DateTimeOffset now)
    {
        RequireEditableStatus("reorder images");
        ArgumentNullException.ThrowIfNull(imageIds);

        var sameImages = imageIds.Count == images.Count
            && imageIds.Distinct().Count() == imageIds.Count
            && imageIds.All(id => images.Any(image => image.Id == id));
        if (!sameImages)
        {
            throw new BusinessRuleViolationException(new Dictionary<string, string[]>
            {
                ["ImageIds"] = ["List every image of the property exactly once."],
            });
        }

        Renumber(imageIds.Select(FindImage).ToList());
        UpdatedAt = now;
    }

    /// <summary>
    /// Who may see the property and its images: the owner always; brokers from OpenForBrokers on (they need it to make
    /// an offer); everyone from Represented on. A draft is private.
    /// </summary>
    /// <param name="userId">The signed-in user, or <c>null</c> for a guest.</param>
    /// <param name="isBroker">Whether the user has the Broker role.</param>
    public bool CanBeViewedBy(Guid? userId, bool isBroker) =>
        PublicStatuses.Contains(Status)
        || (Status == PropertyStatus.OpenForBrokers && isBroker)
        || (userId is { } id && IsOwnedBy(id));

    /// <summary>The statuses everyone may see, also without signing in (the public list).</summary>
    public static readonly IReadOnlyCollection<PropertyStatus> PublicStatuses =
        [PropertyStatus.Represented, PropertyStatus.Listed, PropertyStatus.Sold];

    private PropertyImage FindImage(Guid imageId) =>
        images.FirstOrDefault(image => image.Id == imageId) ?? throw new PropertyImageNotFoundException(imageId);

    private static void Renumber(IReadOnlyList<PropertyImage> ordered)
    {
        for (var order = 0; order < ordered.Count; order++)
        {
            ordered[order].SortOrder = order;
        }
    }

    /// <summary>Whether this seller owns the property.</summary>
    public bool IsOwnedBy(Guid sellerId) => sellerId != Guid.Empty && SellerId == sellerId;

    /// <summary>Whether this broker represents the property (signed contract).</summary>
    public bool IsRepresentedBy(Guid brokerId) => brokerId != Guid.Empty && RepresentingBrokerId == brokerId;

    /// <summary>
    /// Who may change the listing and its images now: the seller while Draft, the representing broker while
    /// Represented. Before the contract the seller prepares it; after it the broker runs it and the seller only sees it.
    /// </summary>
    public bool CanBeEditedBy(Guid userId) =>
        (Status == PropertyStatus.Draft && IsOwnedBy(userId))
        || (Status == PropertyStatus.Represented && IsRepresentedBy(userId));

    /// <summary>Throws when <see cref="CanBeEditedBy"/> says no (the caller already knows the user may see the property).</summary>
    /// <exception cref="PropertyStatusConflictException">Not this user's turn in the current status.</exception>
    public void EnsureCanBeEditedBy(Guid userId, string action)
    {
        if (!CanBeEditedBy(userId))
        {
            throw new PropertyStatusConflictException(action, Status);
        }
    }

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

    private void RequireEditableStatus(string action)
    {
        if (Status is not (PropertyStatus.Draft or PropertyStatus.Represented))
        {
            throw new PropertyStatusConflictException(action, Status);
        }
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
