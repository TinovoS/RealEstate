using System.Security.Claims;
using Identity.Api.Models.Users;
using Identity.Core.Entities.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Services.Users;

/// <summary>Issues signed JWT access tokens.</summary>
public sealed class UserAccessTokenService(IOptions<UserAccessTokenOptions> options)
{
    /// <summary>Claim type of the role.</summary>
    public const string RoleClaimType = "role";

    private readonly UserAccessTokenOptions _options = options.Value;

    /// <summary>Creates a signed token and the login result for the account.</summary>
    public UserLoginResponse CreateAccessToken(UserAccount userAccount)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userAccount.Id),
            new(JwtRegisteredClaimNames.Email, userAccount.Email),
            new(JwtRegisteredClaimNames.Name, $"{userAccount.FirstName} {userAccount.LastName}"),
            new(RoleClaimType, userAccount.Role.ToString()),
        };

        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiresInMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(_options.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        };

        return new UserLoginResponse
        {
            AccessToken = new JsonWebTokenHandler().CreateToken(descriptor),
            ExpiresAt = expiresAt,
            UserId = userAccount.Id,
            Email = userAccount.Email,
            FirstName = userAccount.FirstName,
            LastName = userAccount.LastName,
            Role = userAccount.Role.ToString(),
            CreatedAt = userAccount.CreatedAt,
        };
    }
}
