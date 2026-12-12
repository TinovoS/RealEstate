using System.Threading.RateLimiting;
using Gateway.Api.Health;
using Gateway.Api.Middleware;
using Gateway.Api.Options;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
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
        // Each cluster has its own idle timeout (HttpRequest:ActivityTimeout); when it expires YARP answers 504,
        // and GatewayErrorHandler turns that into ProblemDetails.
        // Each cluster is probed at /health (HealthCheck:Active). AvailableDestinationsPolicy HealthyAndUnknown takes an Unhealthy
        // destination out of rotation, so a cluster with none left answers 503 (ProblemDetails via GatewayErrorHandler).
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

    public static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<AuthRateLimitOptions>()
            .BindConfiguration(AuthRateLimitOptions.SectionName)
            .Validate(o => o.IsValid(), "RateLimiting:Auth:PermitLimit and RateLimiting:Auth:WindowSeconds must be greater than zero.")
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = RateLimitRejectionHandler.OnRejectedAsync;

            // Only routes with "RateLimiterPolicy": "auth" in config use this policy; every other route is unlimited.
            // One fixed window per client IP. X-Forwarded-For is not trusted, so behind a proxy all clients share the proxy's IP.
            options.AddPolicy(AuthRateLimitOptions.PolicyName, context =>
            {
                var limits = context.RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;
                var clientKey = context.Connection.RemoteIpAddress?.ToString() ?? AuthRateLimitOptions.UnknownClientKey;

                return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limits.PermitLimit,
                    Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                    QueueLimit = 0,
                });
            });
        });

        return services;
    }

    public static IServiceCollection AddGatewayHealthChecks(this IServiceCollection services)
    {
        // Readiness only (tag "ready"); /health runs no checks.
        services.AddHealthChecks()
            .AddCheck<DownstreamClustersHealthCheck>(DownstreamClustersHealthCheck.Name, tags: [DownstreamClustersHealthCheck.ReadyTag]);

        return services;
    }
}
