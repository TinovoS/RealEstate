namespace Gateway.Api.Middleware;

// Gives every request one X-Correlation-Id, which is forwarded to the backend, returned to the client
// and added to the logging scope.
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";

    // Key in HttpContext.Items, so later features (e.g. ProblemDetails) can read the id.
    public const string ItemKey = "CorrelationId";

    public const string LogScopeKey = "CorrelationId";

    private const int MaxLength = 128;

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].ToString();
        var correlationId = IsValid(incoming) ? incoming : Guid.NewGuid().ToString("D");

        // Overwrite, so an invalid value is never forwarded; YARP copies request headers, so no transform is needed.
        context.Request.Headers[HeaderName] = correlationId;
        context.Items[ItemKey] = correlationId;

        // Set just before headers are sent, so the header is on every response,
        // also after YARP clears the response on an error or copies a backend header.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using var scope = logger.BeginScope(new Dictionary<string, object> { [LogScopeKey] = correlationId });

        await next(context);
    }

    // Only 1-128 characters from [A-Za-z0-9._:-]; anything else (CR/LF, spaces, ...) could inject headers or forge log lines.
    public static bool IsValid(string? value) =>
        !string.IsNullOrEmpty(value)
        && value.Length <= MaxLength
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or ':' or '-');
}
