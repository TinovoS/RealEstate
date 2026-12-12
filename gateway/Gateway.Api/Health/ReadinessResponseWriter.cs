using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Gateway.Api.Health;

// Used only by /health/ready; /health keeps the default plain-text writer.
public static class ReadinessResponseWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        var clusters = report.Entries.TryGetValue(DownstreamClustersHealthCheck.Name, out var entry)
            ? entry.Data
            : new Dictionary<string, object>();

        return context.Response.WriteAsJsonAsync(new { status = report.Status.ToString(), clusters });
    }
}
