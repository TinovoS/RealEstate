using Gateway.Api.Middleware;

namespace Gateway.Api.Extensions;

public static class WebApplicationExtensions
{
    public static WebApplication UseGatewayPipeline(this WebApplication app)
    {
        // Correlation ID runs first, so every later response (CORS, 404, proxy errors) carries the header.
        app.UseMiddleware<CorrelationIdMiddleware>();

        // Gateway-produced errors (no route, proxy failure) get a ProblemDetails body; backend errors pass through unchanged.
        // Runs after the correlation ID, so the body can include it.
        app.UseStatusCodePages(GatewayErrorHandler.WriteProblemDetailsAsync);

        // CORS runs before the proxy, so the gateway answers preflight requests itself and services never see them.
        app.UseCors();

        // Rate limiting runs after CORS, so preflight requests are answered before they can use up a client's budget.
        // Only routes with a RateLimiterPolicy in config (the auth route) are limited.
        app.UseRateLimiter();

        return app;
    }

    public static WebApplication MapGatewayEndpoints(this WebApplication app)
    {
        // Health of the gateway itself only; downstream services are not checked.
        app.MapHealthChecks("/health");

        app.MapReverseProxy();

        return app;
    }
}
