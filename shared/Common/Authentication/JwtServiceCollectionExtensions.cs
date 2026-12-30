using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace RealEstate.Common.Authentication;

public static class JwtServiceCollectionExtensions
{
    /// <summary>
    /// Checks the access token that Identity issues (Bearer JWT, HMAC-SHA256) with the same rules as Identity:
    /// issuer, audience, signature, lifetime. Claims keep their short names (<c>sub</c>, <c>role</c>),
    /// so <c>[Authorize(Roles = "Seller")]</c> and <c>User.GetUserId()</c> work.
    /// The <c>Jwt</c> settings are checked at startup: without <c>Jwt:Key</c> (at least 32 characters) the service does not start.
    /// </summary>
    public static IServiceCollection AddRealEstateJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Read the settings when the first request comes, not here, so tests and environment variables can change them.
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CreateSigningKey(),
                    ValidateLifetime = true,
                    ClockSkew = jwt.ClockSkew,
                    NameClaimType = RealEstateClaims.Name,
                    RoleClaimType = RealEstateClaims.Role,
                };
            });

        services.AddAuthorization();

        return services;
    }
}
