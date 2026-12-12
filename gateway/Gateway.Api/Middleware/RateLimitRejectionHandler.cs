using System.Globalization;
using System.Threading.RateLimiting;
using Gateway.Api.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Gateway.Api.Middleware;

// Writes the 429 response for a client that is over its rate limit: a Retry-After header and a ProblemDetails body.
// The rate limiter has already set the status code to 429 before this runs.
public static class RateLimitRejectionHandler
{
    public static async ValueTask OnRejectedAsync(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var context = rejected.HttpContext;

        // The fixed-window lease says how long until the window resets; fall back to the configured window.
        var retryAfter = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var leaseRetryAfter)
            ? leaseRetryAfter
            : TimeSpan.FromSeconds(context.RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value.WindowSeconds);

        // Set before the body is written, because headers cannot change after the response starts.
        context.Response.Headers.RetryAfter = GetRetryAfterSeconds(retryAfter).ToString(CultureInfo.InvariantCulture);

        // CustomizeProblemDetails (AddGatewayProblemDetails) adds the correlationId.
        var problemDetailsService = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = ReasonPhrases.GetReasonPhrase(StatusCodes.Status429TooManyRequests),
            },
        });
    }

    // Retry-After is whole seconds: round up, so the client never retries too early, and never send 0.
    public static int GetRetryAfterSeconds(TimeSpan retryAfter) =>
        Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
}
