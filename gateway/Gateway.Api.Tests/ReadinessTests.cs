using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Tests;

// Readiness reports each cluster's YARP health state; liveness stays plain.
public class ReadinessTests
{
    private const string ShortInterval = "00:00:00.250";
    private const string CorrelationHeader = "X-Correlation-Id";

    private static readonly string[] ClusterIds = ["identity", "property", "brokerage", "sales", "review"];

    [Fact]
    public async Task Ready_WithTwoUnhealthyClusters_Returns503AndEachClusterState()
    {
        var backends = await StartBackendsAsync(Status(200), Status(200), Status(503), Status(503), Status(503));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backends, ShortInterval);

            var (status, root) = await PollReadyAsync(client, IsIdentityPropertyHealthyOthersUnhealthy);

            Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
            Assert.Equal("Unhealthy", root.GetProperty("status").GetString());
            Assert.Equal(5, root.GetProperty("clusters").EnumerateObject().Count());
            Assert.Equal("Healthy", ClusterState(root, "identity"));
            Assert.Equal("Healthy", ClusterState(root, "property"));
            Assert.Equal("Unhealthy", ClusterState(root, "brokerage"));
            Assert.Equal("Unhealthy", ClusterState(root, "sales"));
            Assert.Equal("Unhealthy", ClusterState(root, "review"));
        }
        finally
        {
            await StopAllAsync(backends);
        }
    }

    [Fact]
    public async Task Health_WhenClustersAreUnhealthy_StaysPlainHealthy()
    {
        var backends = await StartBackendsAsync(Status(200), Status(200), Status(503), Status(503), Status(503));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backends, ShortInterval);

            await PollReadyAsync(client, IsIdentityPropertyHealthyOthersUnhealthy);

            using var response = await client.GetAsync("/health");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
            Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            await StopAllAsync(backends);
        }
    }

    [Fact]
    public async Task Ready_WithAllClustersHealthy_Returns200()
    {
        var backends = await StartBackendsAsync(Status(200), Status(200), Status(200), Status(200), Status(200));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backends, ShortInterval);

            var (status, root) = await PollReadyAsync(
                client, (_, body) => ClusterIds.All(id => ClusterState(body, id) == "Healthy"));

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal("Healthy", root.GetProperty("status").GetString());
            Assert.All(ClusterIds, id => Assert.Equal("Healthy", ClusterState(root, id)));
        }
        finally
        {
            await StopAllAsync(backends);
        }
    }

    [Fact]
    public async Task Ready_BeforeAnyProbeCompletes_Returns200WithUnknownClusters()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Probes never finish until released, so this holds whether or not YARP sends a first probe at startup.
        RequestDelegate hanging = async ctx =>
        {
            try
            {
                await release.Task.WaitAsync(ctx.RequestAborted);
            }
            catch (OperationCanceledException)
            {
            }
        };
        var backends = await StartBackendsAsync(hanging, hanging, hanging, hanging, hanging);
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backends, "00:05:00", "00:01:00");

            using var response = await client.GetAsync("/health/ready");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = json.RootElement;

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Degraded", root.GetProperty("status").GetString());
            Assert.Equal(5, root.GetProperty("clusters").EnumerateObject().Count());
            Assert.All(ClusterIds, id => Assert.Equal("Unknown", ClusterState(root, id)));
        }
        finally
        {
            release.TrySetResult();
            await StopAllAsync(backends);
        }
    }

    [Fact]
    public async Task UnhealthyCluster_ProxiedRequest_Returns503ProblemDetails()
    {
        var backends = await StartBackendsAsync(Status(200), Status(200), Status(503), Status(503), Status(503));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backends, ShortInterval);

            await PollReadyAsync(client, IsIdentityPropertyHealthyOthersUnhealthy);

            using var response = await client.GetAsync("/api/brokerage/1");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(503, json.RootElement.GetProperty("status").GetInt32());
            Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
            Assert.Equal(
                Assert.Single(response.Headers.GetValues(CorrelationHeader)),
                json.RootElement.GetProperty("correlationId").GetString());

            // A healthy cluster still forwards.
            using var healthyResponse = await client.GetAsync("/api/users/1");
            Assert.Equal(HttpStatusCode.OK, healthyResponse.StatusCode);
            Assert.Equal("ok", await healthyResponse.Content.ReadAsStringAsync());
        }
        finally
        {
            await StopAllAsync(backends);
        }
    }

    [Fact]
    public async Task Ready_WhenBackendRefusesConnections_ReportsUnhealthyJson()
    {
        var backends = await StartBackendsAsync(Status(200), Status(200), Status(200), Status(200), Status(200));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            var settings = new Dictionary<string, string?>();
            for (var i = 0; i < ClusterIds.Length; i++)
            {
                settings[$"ReverseProxy:Clusters:{ClusterIds[i]}:Destinations:d1:Address"] = backends[i].Urls.Single() + "/";
            }

            // Only sales points at a port where nobody listens.
            settings["ReverseProxy:Clusters:sales:Destinations:d1:Address"] = $"http://127.0.0.1:{GatewayTestHelpers.GetUnusedLoopbackPort()}/";

            foreach (var id in ClusterIds)
            {
                settings[$"ReverseProxy:Clusters:{id}:HealthCheck:Active:Interval"] = ShortInterval;
            }

            using var client = GatewayTestHelpers.WithSettings(factory, settings).CreateClient();

            var (status, root) = await PollReadyAsync(client, (_, body) => ClusterState(body, "sales") == "Unhealthy");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
            Assert.Equal("Healthy", ClusterState(root, "identity"));
            using var response = await client.GetAsync("/health/ready");
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            await StopAllAsync(backends);
        }
    }

    [Theory]
    [InlineData("identity")]
    [InlineData("property")]
    [InlineData("brokerage")]
    [InlineData("sales")]
    [InlineData("review")]
    public async Task Cluster_HasActiveHealthCheckFromAppSettings(string clusterId)
    {
        await using var factory = new WebApplicationFactory<Program>();
        var config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
        var cluster = Assert.Single(config.Clusters, c => c.ClusterId == clusterId);

        var active = cluster.HealthCheck?.Active;
        Assert.NotNull(active);
        Assert.True(active.Enabled);
        Assert.Equal<TimeSpan?>(TimeSpan.FromSeconds(10), active.Interval);
        // Longer than a service's slow first /health after start (Identity takes ~11 s).
        Assert.Equal<TimeSpan?>(TimeSpan.FromSeconds(15), active.Timeout);
        Assert.Equal("ConsecutiveFailures", active.Policy);
        Assert.Equal("/health", active.Path);
        Assert.Equal("HealthyAndUnknown", cluster.HealthCheck?.AvailableDestinationsPolicy);
    }

    private static bool IsIdentityPropertyHealthyOthersUnhealthy(HttpStatusCode status, JsonElement root) =>
        status == HttpStatusCode.ServiceUnavailable
        && ClusterState(root, "identity") == "Healthy"
        && ClusterState(root, "property") == "Healthy"
        && ClusterState(root, "brokerage") == "Unhealthy"
        && ClusterState(root, "sales") == "Unhealthy"
        && ClusterState(root, "review") == "Unhealthy";

    // One fake backend per cluster (in ClusterIds order); only /health uses the given handler.
    private static async Task<List<WebApplication>> StartBackendsAsync(params RequestDelegate[] healthHandlers)
    {
        var backends = new List<WebApplication>();
        foreach (var healthHandler in healthHandlers)
        {
            backends.Add(await GatewayTestHelpers.StartFakeBackendAsync(
                ctx => ctx.Request.Path == "/health" ? healthHandler(ctx) : ctx.Response.WriteAsync("ok")));
        }

        return backends;
    }

    private static RequestDelegate Status(int code) => ctx =>
    {
        ctx.Response.StatusCode = code;
        return Task.CompletedTask;
    };

    private static async Task StopAllAsync(List<WebApplication> backends)
    {
        foreach (var backend in backends)
        {
            await backend.StopAsync();
            await backend.DisposeAsync();
        }
    }

    private static HttpClient CreateClient(
        WebApplicationFactory<Program> factory, List<WebApplication> backends, string interval, string? timeout = null)
    {
        var settings = new Dictionary<string, string?>();
        for (var i = 0; i < ClusterIds.Length; i++)
        {
            var prefix = $"ReverseProxy:Clusters:{ClusterIds[i]}";
            settings[$"{prefix}:Destinations:d1:Address"] = backends[i].Urls.Single() + "/";
            settings[$"{prefix}:HealthCheck:Active:Interval"] = interval;
            if (timeout is not null)
            {
                settings[$"{prefix}:HealthCheck:Active:Timeout"] = timeout;
            }
        }

        return GatewayTestHelpers.WithSettings(factory, settings).CreateClient();
    }

    // Polls /health/ready (bounded to 10 s) until the condition holds.
    private static async Task<(HttpStatusCode Status, JsonElement Root)> PollReadyAsync(
        HttpClient client, Func<HttpStatusCode, JsonElement, bool> isDone)
    {
        var stopwatch = Stopwatch.StartNew();
        var lastStatus = default(HttpStatusCode);
        var lastBody = string.Empty;
        while (stopwatch.Elapsed < TimeSpan.FromSeconds(10))
        {
            using var response = await client.GetAsync("/health/ready");
            lastStatus = response.StatusCode;
            lastBody = await response.Content.ReadAsStringAsync();
            using var json = JsonDocument.Parse(lastBody);
            if (isDone(lastStatus, json.RootElement))
            {
                return (lastStatus, json.RootElement.Clone());
            }

            await Task.Delay(50);
        }

        Assert.Fail($"/health/ready did not reach the expected state in 10 s. Last: {(int)lastStatus} {lastBody}");
        return default;
    }

    private static string? ClusterState(JsonElement root, string id) =>
        root.GetProperty("clusters").GetProperty(id).GetString();
}
