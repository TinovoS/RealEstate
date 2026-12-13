using System.Security.Claims;

namespace RealEstate.Common.Authentication;

/// <summary>Reads the signed-in user's data from <c>User</c> in a controller.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>The user id from the <c>sub</c> claim, or <c>null</c> when it is missing or not a GUID.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(RealEstateClaims.UserId), out var id) ? id : null;

    /// <summary>The user's email from the <c>email</c> claim.</summary>
    public static string? GetEmail(this ClaimsPrincipal user) => user.FindFirstValue(RealEstateClaims.Email);

    /// <summary>The user's role from the <c>role</c> claim.</summary>
    public static string? GetRole(this ClaimsPrincipal user) => user.FindFirstValue(RealEstateClaims.Role);
}
