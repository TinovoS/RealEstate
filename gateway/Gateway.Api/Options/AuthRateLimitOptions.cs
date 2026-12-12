namespace Gateway.Api.Options;

// Fixed-window limit for the auth route (login, register), per client IP.
public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    // Name used by "RateLimiterPolicy" on the auth route in the ReverseProxy config.
    public const string PolicyName = "auth";

    // Partition key when the client IP is unknown; all such clients share one budget.
    public const string UnknownClientKey = "unknown";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;

    public bool IsValid() => PermitLimit > 0 && WindowSeconds > 0;
}
