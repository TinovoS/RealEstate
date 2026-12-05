namespace Identity.Core.Enums.Users;

/// <summary>User role. The database and the access token store its name.</summary>
public enum UserRole
{
    /// <summary>Offers a property for sale.</summary>
    Seller,

    /// <summary>Represents a seller and sells the property.</summary>
    Broker,

    /// <summary>Makes offers to buy a property.</summary>
    Buyer,
}
