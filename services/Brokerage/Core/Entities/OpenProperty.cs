namespace Brokerage.Core.Entities;

/// <summary>
/// A property the seller opened for broker offers. Brokerage keeps its own copy from the
/// <c>PropertyOpenedForBrokers</c> event, so it can check offers without calling the Property service.
/// </summary>
public sealed class OpenProperty
{
    /// <summary>Same limit as the title in the Property service.</summary>
    public const int MaxTitleLength = 120;

    /// <summary>Same limit as the city in the Property service.</summary>
    public const int MaxCityLength = 100;

    private OpenProperty()
    {
    }

    /// <summary>The property's id in the Property service (also the key here).</summary>
    public Guid PropertyId { get; private set; }

    /// <summary>The seller who owns the property; only this seller may choose a broker.</summary>
    public Guid SellerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    /// <summary>When Brokerage got the event (UTC).</summary>
    public DateTimeOffset OpenedAt { get; private set; }

    public static OpenProperty Create(Guid propertyId, Guid sellerId, string title, string city, DateTimeOffset now)
    {
        if (propertyId == Guid.Empty)
        {
            throw new ArgumentException("The property id is empty.", nameof(propertyId));
        }

        if (sellerId == Guid.Empty)
        {
            throw new ArgumentException("The seller id is empty.", nameof(sellerId));
        }

        return new OpenProperty
        {
            PropertyId = propertyId,
            SellerId = sellerId,
            Title = Cut(title, MaxTitleLength),
            City = Cut(city, MaxCityLength),
            OpenedAt = now,
        };
    }

    public bool IsOwnedBy(Guid sellerId) => SellerId == sellerId;

    // The Property service already checked the text; cutting here only keeps a bad event from failing forever.
    private static string Cut(string? text, int maxLength)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
