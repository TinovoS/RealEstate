using Microsoft.Extensions.Diagnostics.HealthChecks;
using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Model;

namespace Gateway.Api.Health;

// Reads YARP's live proxy state; probes are done by YARP's active health checks from config.
public sealed class DownstreamClustersHealthCheck(IProxyStateLookup proxyState) : IHealthCheck
{
    public const string Name = "downstream-clusters";
    public const string ReadyTag = "ready";

    public const string Healthy = "Healthy";
    public const string Unhealthy = "Unhealthy";

    // Unknown = not probed yet.
    public const string Unknown = "Unknown";

    public static string GetClusterState(ClusterState cluster)
    {
        var destinations = cluster.Destinations.Values;

        if (destinations.Any(d => d.Health.Active == DestinationHealth.Healthy))
        {
            return Healthy;
        }

        // A cluster with no destinations is also Unhealthy (All on an empty list is true).
        if (destinations.All(d => d.Health.Active == DestinationHealth.Unhealthy))
        {
            return Unhealthy;
        }

        return Unknown;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var states = proxyState.GetClusters()
            .OrderBy(c => c.ClusterId, StringComparer.Ordinal)
            .ToDictionary(c => c.ClusterId, c => (object)GetClusterState(c));

        HealthCheckResult result;
        if (states.Values.Any(v => (string)v == Unhealthy))
        {
            result = HealthCheckResult.Unhealthy("At least one downstream cluster is unhealthy.", data: states);
        }
        else if (states.Values.Any(v => (string)v == Unknown))
        {
            result = HealthCheckResult.Degraded("Some downstream clusters have not been probed yet.", data: states);
        }
        else
        {
            result = HealthCheckResult.Healthy("All downstream clusters are healthy.", states);
        }

        return Task.FromResult(result);
    }
}
