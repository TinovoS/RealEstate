namespace RealEstate.Common.Authentication;

/// <summary>
/// User roles, as Identity writes them into the token.
/// Use them in <c>[Authorize(Roles = RealEstateRoles.Seller)]</c>.
/// </summary>
public static class RealEstateRoles
{
    public const string Buyer = "Buyer";
    public const string Seller = "Seller";
    public const string Broker = "Broker";
}
