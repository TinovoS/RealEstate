using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Brokerage.Tests;

/// <summary>Access tokens like the ones Identity issues, signed with the test key.</summary>
internal static class TestTokens
{
    public static string Create(Guid userId, string role, string? key = null) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "identity-service",
            Audience = "realestate",
            Expires = DateTime.UtcNow.AddHours(1),
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", userId.ToString()),
                new Claim("email", $"{role.ToLowerInvariant()}@test.local"),
                new Claim("name", $"Test {role}"),
                new Claim("role", role),
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? BrokerageApiFactory.JwtKey)),
                SecurityAlgorithms.HmacSha256),
        });
}
