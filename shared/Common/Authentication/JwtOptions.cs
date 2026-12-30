using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace RealEstate.Common.Authentication;

/// <summary>
/// Settings for checking the access token that Identity issues, from the <c>Jwt</c> section.
/// The values must be the same as in Identity.
/// </summary>
public sealed class JwtOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Who issued the token.</summary>
    [Required]
    public string Issuer { get; set; } = "identity-service";

    /// <summary>Who the token is meant for.</summary>
    [Required]
    public string Audience { get; set; } = "realestate";

    /// <summary>Secret HMAC key from the <c>Key</c> setting (at least 32 characters). It has no default.</summary>
    [Required]
    [MinLength(32)]
    [ConfigurationKeyName("Key")]
    public string? SigningKey { get; set; }

    /// <summary>Allowed difference between the clocks of Identity and this service.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:05:00")]
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>The key used to check the token signature.</summary>
    public SymmetricSecurityKey CreateSigningKey()
    {
        var signingKey = SigningKey ?? throw new InvalidOperationException("Jwt setting 'Key' is missing.");

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
    }
}
