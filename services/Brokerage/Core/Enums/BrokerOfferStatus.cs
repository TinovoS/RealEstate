namespace Brokerage.Core.Enums;

/// <summary>
/// Where a broker's offer stands. Only <see cref="Pending"/> is active; <see cref="Accepted"/> and
/// <see cref="Rejected"/> come from the seller's choice (the seller picks one offer, the others are rejected).
/// </summary>
public enum BrokerOfferStatus
{
    /// <summary>Waiting for the seller.</summary>
    Pending,

    /// <summary>The seller chose this offer.</summary>
    Accepted,

    /// <summary>The seller chose another offer.</summary>
    Rejected,

    /// <summary>The broker took the offer back.</summary>
    Withdrawn,

    /// <summary>The validity date passed before the seller answered.</summary>
    Expired,
}
