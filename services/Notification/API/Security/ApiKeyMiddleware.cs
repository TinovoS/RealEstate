using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Notification.Api.Security;

/// <summary>
/// Lets a request through only when it carries the configured key in the <c>X-Api-Key</c> header.
/// <c>/health</c> stays open, so Docker and monitoring can check the service without the key.
/// </summary>
public sealed class ApiKeyMiddleware(RequestDelegate next, IOptions<ApiKeyOptions> options)
{
    public const string ProblemTitle = "A valid X-Api-Key header is required.";

    private readonly byte[] expectedKey = Encoding.UTF8.GetBytes(options.Value.Key);

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetailsService)
    {
        if (context.Request.Path.StartsWithSegments("/health") || HasValidKey(context.Request))
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;

        // TryWrite: a client that does not accept JSON gets the bare 401.
        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = ProblemTitle,
            },
        });
    }

    private bool HasValidKey(HttpRequest request)
    {
        if (!request.Headers.TryGetValue(ApiKeyOptions.HeaderName, out var values) || values.Count != 1)
        {
            return false;
        }

        // Fixed-time comparison, so the answer time does not reveal how much of the key was right.
        var givenKey = Encoding.UTF8.GetBytes(values[0] ?? string.Empty);
        return CryptographicOperations.FixedTimeEquals(givenKey, expectedKey);
    }
}
