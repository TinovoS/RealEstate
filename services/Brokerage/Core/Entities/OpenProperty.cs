using Brokerage.Core.Exceptions;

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

    /// <summary>Longest email address (RFC 5321).</summary>
    public const int MaxEmailLength = 254;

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

    /// <summary>The offer the seller accepted; from then on the property takes no new offers.</summary>
    public Guid? ChosenOfferId { get; private set; }

    public DateTimeOffset? BrokerChosenAt { get; private set; }

    /// <summary>The seller's email from the token at the moment of the choice; the contract puts it in <c>BrokerContractSigned</c>.</summary>
    public string? SellerEmail { get; private set; }

    /// <summary>Brokers may still send offers: no offer has been accepted yet.</summary>
    public bool IsAcceptingOffers => ChosenOfferId is null;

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

    /// <summary>The seller chose a broker: remembers the offer and the seller's email. Only once.</summary>
    /// <exception cref="BrokerOfferConflictException">A broker was already chosen.</exception>
    public void ChooseBroker(Guid offerId, string sellerEmail, DateTimeOffset now)
    {
        if (!IsAcceptingOffers)
        {
            throw new BrokerOfferConflictException("A broker was already chosen for this property.");
        }

        ChosenOfferId = offerId;
        BrokerChosenAt = now;
        SellerEmail = Cut(sellerEmail, MaxEmailLength);
    }

    // The Property service already checked the text; cutting here only keeps a bad event from failing forever.
    private static string Cut(string? text, int maxLength)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
