namespace Sales.Core.Entities.Auctions;

/// <summary>Property that a broker can sell in an auction.</summary>
public sealed class AuctionProperty
{
    /// <summary>Creates the property from a signed contract.</summary>
    public AuctionProperty(Guid propertyId, Guid sellerId, Guid brokerId, string brokerEmail)
    {
        PropertyId = propertyId;
        SellerId = sellerId;
        BrokerId = brokerId;
        BrokerEmail = brokerEmail;
    }

    /// <summary>Property id.</summary>
    public Guid PropertyId { get; private set; }

    /// <summary>Owner of the property. Buyers must never see this id.</summary>
    public Guid SellerId { get; private set; }

    /// <summary>Broker who represents the property.</summary>
    public Guid BrokerId { get; private set; }

    /// <summary>Email of the broker, for the message about an ended auction.</summary>
    public string BrokerEmail { get; private set; }
}
