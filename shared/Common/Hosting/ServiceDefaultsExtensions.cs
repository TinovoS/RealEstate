using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RealEstate.Common.Authentication;
using Scalar.AspNetCore;

namespace RealEstate.Common.Hosting;

/// <summary>
/// The setup every RealEstate service needs, in two calls:
/// <c>builder.Services.AddRealEstateServiceDefaults(builder.Configuration)</c> and
/// <c>app.UseRealEstateServiceDefaults("Property API")</c>.
/// </summary>
public static class ServiceDefaultsExtensions
{
    /// <summary>
    /// Registers ProblemDetails errors, health checks, the token check (<see cref="JwtServiceCollectionExtensions.AddRealEstateJwt"/>)
    /// and the API description (<see cref="OpenApiServiceCollectionExtensions.AddRealEstateOpenApi"/>).
    /// </summary>
    public static IServiceCollection AddRealEstateServiceDefaults(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddProblemDetails();
        services.AddHealthChecks();
        services.AddRealEstateJwt(configuration);
        services.AddRealEstateOpenApi();

        return services;
    }

    /// <summary>
    /// Adds, in this order: unhandled exceptions as 500 ProblemDetails, empty error responses (401, 403, 404) as ProblemDetails,
    /// in Development the API page at <c>/api</c> (Scalar, with the Authorize field) and <c>/openapi/v1.json</c>,
    /// the token check, and <c>GET /health</c> (no token needed; the gateway calls it every 10 s).
    /// Call it right after <c>builder.Build()</c>, before <c>app.MapControllers()</c>.
    /// </summary>
    public static WebApplication UseRealEstateServiceDefaults(this WebApplication app, string apiTitle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiTitle);

        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference("/api", options => options
                .WithTitle(apiTitle)
                .AddPreferredSecuritySchemes(JwtBearerDefaults.AuthenticationScheme)
                .EnablePersistentAuthentication());
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealthChecks("/health");

        return app;
    }
}
