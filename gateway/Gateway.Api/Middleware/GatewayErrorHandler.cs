using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Api.Middleware;

// Turns empty error responses that the gateway itself produced into ProblemDetails.
// Errors from a real backend are left exactly as the backend sent them.
public static class GatewayErrorHandler
{
    public const string FallbackTitle = "Gateway error";

    // Gateway-produced: no route matched (404), or YARP reported a proxy failure (502, 503, 504, ...).
    public static bool IsGatewayError(HttpContext context) =>
        context.GetEndpoint() is null || context.Features.Get<IForwarderErrorFeature>() is not null;

    // Called by UseStatusCodePages for every 4xx/5xx response that has no body yet.
    public static async Task WriteProblemDetailsAsync(StatusCodeContext statusCodeContext)
    {
        var context = statusCodeContext.HttpContext;

        // A backend's own error passes through unchanged.
        if (!IsGatewayError(context))
        {
            return;
        }

        var status = context.Response.StatusCode;
        var title = ReasonPhrases.GetReasonPhrase(status);
        var problemDetailsService = context.RequestServices.GetRequiredService<IProblemDetailsService>();

        // Only status and title; the exception from YARP is never written, so no internal details leak.
        // TryWrite: if the client does not accept JSON, the response stays as it is.
        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = string.IsNullOrEmpty(title) ? FallbackTitle : title,
            },
        });
    }
}
