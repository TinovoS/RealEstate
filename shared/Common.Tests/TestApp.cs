using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RealEstate.Common.Authentication;
using RealEstate.Common.Hosting;

namespace RealEstate.Common.Tests;

/// <summary>A tiny in-memory service that uses the shared setup, like Property or Sales would.</summary>
internal static class TestApp
{
    public const string Key = "test-signing-key-that-is-at-least-32-characters";
    public const string UserId = "11111111-1111-1111-1111-111111111111";

    public static async Task<WebApplication> StartAsync(string environment = "Production", string? key = Key)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = key });

        builder.Services.AddRealEstateServiceDefaults(builder.Configuration);

        var app = builder.Build();
        app.UseRealEstateServiceDefaults("Test API");

        app.MapGet("/me", (ClaimsPrincipal user) => new { id = user.GetUserId(), email = user.GetEmail(), role = user.GetRole() })
            .RequireAuthorization();
        app.MapGet("/sellers-only", () => "ok")
            .RequireAuthorization(policy => policy.RequireRole(RealEstateRoles.Seller, RealEstateRoles.Broker));
        app.MapGet("/boom", string () => throw new InvalidOperationException("secret detail"));

        await app.StartAsync();
        return app;
    }

    /// <summary>A token shaped like the one Identity issues.</summary>
    public static string CreateToken(
        string role = RealEstateRoles.Seller,
        string key = Key,
        string issuer = "identity-service",
        string audience = "realestate",
        DateTime? expires = null)
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(30);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = expiresAt.AddHours(-1),
            IssuedAt = expiresAt.AddHours(-1),
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, UserId),
                new Claim(JwtRegisteredClaimNames.Email, "ana@example.com"),
                new Claim(JwtRegisteredClaimNames.Name, "Ana Anic"),
                new Claim("role", role),
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });
    }

    public static HttpClient Client(this WebApplication app, string? token = null)
    {
        var client = app.GetTestClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        }

        return client;
    }
}
