namespace Property.Core.Enums;

/// <summary>
/// Where the property is in the sale. Only Property changes it:
/// Draft → OpenForBrokers → Represented → Listed → Sold, and Listed → Represented when a sale fails.
/// </summary>
public enum PropertyStatus
{
    /// <summary>The seller is writing the listing; only the seller sees it.</summary>
    Draft,

    /// <summary>Brokers can send offers.</summary>
    OpenForBrokers,

    /// <summary>A representation contract is signed; the broker manages the listing.</summary>
    Represented,

    /// <summary>An auction is open.</summary>
    Listed,

    /// <summary>The sale is confirmed.</summary>
    Sold,
}
