namespace RealEstate.Common.Authentication;

/// <summary>Names of the claims in the access token that Identity issues.</summary>
public static class RealEstateClaims
{
    /// <summary>User id (a GUID).</summary>
    public const string UserId = "sub";

    /// <summary>The user's email address.</summary>
    public const string Email = "email";

    /// <summary>The user's full name.</summary>
    public const string Name = "name";

    /// <summary>The user's role, one of <see cref="RealEstateRoles"/>.</summary>
    public const string Role = "role";
}
