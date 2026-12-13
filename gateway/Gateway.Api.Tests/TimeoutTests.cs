using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Tests;

// Each cluster has its own idle timeout from config; a backend that is too slow gives 504 ProblemDetails.
public class TimeoutTests
{
    private const string CorrelationHeader = "X-Correlation-Id";
    private const string ShortTimeout = "00:00:00.200";

    [Fact]
    public async Task SlowBackend_OverClusterTimeout_Returns504ProblemDetailsAndBackendIsAborted()
    {
        var backendAborted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(async context =>
        {
            try
            {
                // Far longer than the 200 ms cluster timeout; the delay ends early when the gateway drops the call.
                await Task.Delay(TimeSpan.FromSeconds(10), context.RequestAborted);
                await context.Response.WriteAsync("too late");
            }
            catch (OperationCanceledException)
            {
                backendAborted.TrySetResult();
            }
        });
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?>
                {
                    ["ReverseProxy:Clusters:identity:Destinations:d1:Address"] = backend.Urls.Single() + "/",
                    ["ReverseProxy:Clusters:identity:HttpRequest:ActivityTimeout"] = ShortTimeout,
                })
                .CreateClient();

            var stopwatch = Stopwatch.StartNew();
            using var response = await client.GetAsync("/api/users/1");
            stopwatch.Stop();

            Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(504, json.RootElement.GetProperty("status").GetInt32());
            Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
            Assert.Equal(
                Assert.Single(response.Headers.GetValues(CorrelationHeader)),
                json.RootElement.GetProperty("correlationId").GetString());

            // The short cluster timeout fired, not the 30 s default or the backend's 10 s delay.
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"Took {stopwatch.Elapsed}.");

            // The backend saw the dropped call and stopped waiting (no hanging handler).
            await backendAborted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task ShortTimeoutOnOneCluster_DoesNotAffectAnotherCluster()
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(async context =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(1), context.RequestAborted);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await context.Response.WriteAsync("in time");
        });
        try
        {
            var address = backend.Urls.Single() + "/";
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?>
                {
                    ["ReverseProxy:Clusters:identity:Destinations:d1:Address"] = address,
                    ["ReverseProxy:Clusters:property:Destinations:d1:Address"] = address,
                    ["ReverseProxy:Clusters:identity:HttpRequest:ActivityTimeout"] = ShortTimeout,
                })
                .CreateClient();

            using var propertyResponse = await client.GetAsync("/api/properties/1");
            Assert.Equal(HttpStatusCode.OK, propertyResponse.StatusCode);
            Assert.Equal("in time", await propertyResponse.Content.ReadAsStringAsync());

            // Same backend and delay, but the short setting is active for this cluster.
            using var identityResponse = await client.GetAsync("/api/users/1");
            Assert.Equal(HttpStatusCode.GatewayTimeout, identityResponse.StatusCode);
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Theory]
    [InlineData("identity")]
    [InlineData("property")]
    [InlineData("brokerage")]
    [InlineData("sales")]
    [InlineData("review")]
    public async Task Cluster_HasExplicitThirtySecondActivityTimeout(string clusterId)
    {
        await using var factory = new WebApplicationFactory<Program>();
        var config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
        var cluster = Assert.Single(config.Clusters, c => c.ClusterId == clusterId);

        // Null would mean YARP's 100 s default; the value must be set explicitly in appsettings.json.
        Assert.Equal<TimeSpan?>(TimeSpan.FromSeconds(30), cluster.HttpRequest?.ActivityTimeout);
    }
}
