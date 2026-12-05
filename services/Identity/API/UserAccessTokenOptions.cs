using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api;

/// <summary>Access token settings from the <c>Jwt</c> section.</summary>
public sealed class UserAccessTokenOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Token issuer.</summary>
    public string Issuer { get; set; } = "identity-service";

    /// <summary>Token audience.</summary>
    public string Audience { get; set; } = "realestate";

    /// <summary>Secret HMAC key from the <c>Key</c> setting. It has no default.</summary>
    [MinLength(32)]
    [ConfigurationKeyName("Key")]
    public string? SigningKey { get; set; }

    /// <summary>Token lifetime in minutes.</summary>
    [Range(1, 1440)]
    public int ExpiresInMinutes { get; set; } = 60;

    /// <summary>Signing and validation key.</summary>
    public SymmetricSecurityKey CreateSigningKey()
    {
        var signingKey = SigningKey ?? throw new InvalidOperationException("Jwt setting 'Key' is missing.");

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
    }
}
