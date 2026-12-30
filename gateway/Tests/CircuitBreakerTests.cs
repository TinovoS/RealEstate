using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Tests;

// YARP probes /health of each service and stops sending requests to a service that fails.
public class CircuitBreakerTests
{
    [Fact]
    public async Task UnhealthyService_Gets503_OthersAreStillForwarded()
    {
        // Only /health fails, so a 503 on another path can come only from the gateway.
        await using var unhealthy = await GatewayTestHelpers.StartFakeBackendAsync(context =>
        {
            if (context.Request.Path == "/health")
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return Task.CompletedTask;
            }

            return context.Response.WriteAsync("ok");
        });
        await using var healthy = await GatewayTestHelpers.StartFakeBackendAsync(context => context.Response.WriteAsync("ok"));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?>
                {
                    ["ReverseProxy:Clusters:brokerage:Destinations:d1:Address"] = unhealthy.Urls.Single() + "/",
                    ["ReverseProxy:Clusters:brokerage:HealthCheck:Active:Interval"] = "00:00:00.250",
                    ["ReverseProxy:Clusters:identity:Destinations:d1:Address"] = healthy.Urls.Single() + "/",
                    ["ReverseProxy:Clusters:identity:HealthCheck:Active:Interval"] = "00:00:00.250",
                })
                .CreateClient();

            Assert.Equal(HttpStatusCode.ServiceUnavailable, await PollUntilUnavailableAsync(client, "/brokerage/1"));

            using var unavailable = await client.GetAsync("/brokerage/1");
            Assert.Equal("application/problem+json", unavailable.Content.Headers.ContentType?.MediaType);

            using var forwarded = await client.GetAsync("/users/1");
            Assert.Equal(HttpStatusCode.OK, forwarded.StatusCode);

            // /health describes the gateway only.
            Assert.Equal("Healthy", await client.GetStringAsync("/health"));
        }
        finally
        {
            await unhealthy.StopAsync();
            await healthy.StopAsync();
        }
    }

    [Fact]
    public async Task EveryCluster_ProbesHealthOfItsService()
    {
        await using var factory = new WebApplicationFactory<Program>();

        var config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();

        Assert.All(config.Clusters, cluster =>
        {
            Assert.Equal("HealthyAndUnknown", cluster.HealthCheck?.AvailableDestinationsPolicy);
            Assert.True(cluster.HealthCheck?.Active?.Enabled);
            Assert.Equal("/health", cluster.HealthCheck?.Active?.Path);
            Assert.Equal(TimeSpan.FromSeconds(10), cluster.HealthCheck?.Active?.Interval);
            Assert.Equal(TimeSpan.FromSeconds(15), cluster.HealthCheck?.Active?.Timeout);
        });
    }

    private static async Task<HttpStatusCode> PollUntilUnavailableAsync(HttpClient client, string path)
    {
        var stopwatch = Stopwatch.StartNew();
        while (true)
        {
            using var response = await client.GetAsync(path);
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable || stopwatch.Elapsed > TimeSpan.FromSeconds(10))
            {
                return response.StatusCode;
            }

            await Task.Delay(100);
        }
    }
}
