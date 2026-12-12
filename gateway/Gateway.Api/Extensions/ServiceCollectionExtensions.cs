using Gateway.Api.Middleware;
using Gateway.Api.Options;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace Gateway.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGatewayCors(this IServiceCollection services)
    {
        services.AddOptions<GatewayCorsOptions>()
            .BindConfiguration(GatewayCorsOptions.SectionName)
            .Validate(o => o.HasValidOrigins(), "Cors:AllowedOrigins must list at least one origin, and '*' is not allowed.")
            .ValidateOnStart();

        services.AddCors();

        // CORS: allowed origins come from config; no credentials, because the token travels in the Authorization header.
        // Origins are read from options when CORS is first used, so config overrides (e.g. in tests) apply.
        // Browsers let JavaScript read only exposed response headers; Retry-After is for 429 responses.
        services.AddOptions<CorsOptions>().Configure<IOptions<GatewayCorsOptions>>((cors, gateway) =>
            cors.AddDefaultPolicy(policy => policy.WithOrigins(gateway.Value.AllowedOrigins).AllowAnyMethod().AllowAnyHeader()
                .WithExposedHeaders(CorrelationIdMiddleware.HeaderName, "Retry-After")));

        return services;
    }

    public static IServiceCollection AddGatewayProxy(this IServiceCollection services, IConfiguration configuration)
    {
        // Routes and clusters live only in the "ReverseProxy" config section.
        // Every route strips "/api" through a config transform, because the services have no "/api" prefix.
        services.AddReverseProxy()
            .LoadFromConfig(configuration.GetSection("ReverseProxy"));

        return services;
    }

    public static IServiceCollection AddGatewayProblemDetails(this IServiceCollection services)
    {
        // Every ProblemDetails body carries the request's correlation id, the same value as the X-Correlation-Id header.
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            if (context.HttpContext.Items[CorrelationIdMiddleware.ItemKey] is string correlationId)
            {
                context.ProblemDetails.Extensions["correlationId"] = correlationId;
            }
        });

        return services;
    }

    public static IServiceCollection AddGatewayHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks();

        return services;
    }
}
