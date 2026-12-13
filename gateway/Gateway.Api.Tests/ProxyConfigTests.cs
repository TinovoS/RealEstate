using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Tests;

// Checks the YARP config loaded from appsettings.json; no request is sent.
public class ProxyConfigTests
{
    [Fact]
    public async Task Config_HasExactlyElevenRoutes()
    {
        await using var factory = new WebApplicationFactory<Program>();

        var config = GetProxyConfig(factory);

        Assert.Equal(11, config.Routes.Count);
    }

    [Theory]
    [InlineData("/api/auth/{**catch-all}", "identity")]
    [InlineData("/api/users/{**catch-all}", "identity")]
    [InlineData("/api/brokers/{**catch-all}", "identity")]
    [InlineData("/api/properties/{**catch-all}", "property")]
    [InlineData("/api/broker-offers/{**catch-all}", "brokerage")]
    [InlineData("/api/contracts/{**catch-all}", "brokerage")]
    [InlineData("/api/brokerage/{**catch-all}", "brokerage")]
    [InlineData("/api/bids/{**catch-all}", "sales")]
    [InlineData("/api/transactions/{**catch-all}", "sales")]
    [InlineData("/api/auctions/{**catch-all}", "sales")]
    [InlineData("/api/reviews/{**catch-all}", "review")]
    public async Task Route_TargetsExpectedClusterAndStripsApiPrefix(string path, string clusterId)
    {
        await using var factory = new WebApplicationFactory<Program>();

        var config = GetProxyConfig(factory);

        var route = Assert.Single(config.Routes, r => r.Match.Path == path);
        Assert.Equal(clusterId, route.ClusterId);
        // Services have no "/api" prefix, so every route must strip it before forwarding.
        Assert.NotNull(route.Transforms);
        var transform = Assert.Single(route.Transforms);
        var entry = Assert.Single(transform);
        Assert.Equal("PathRemovePrefix", entry.Key);
        Assert.Equal("/api", entry.Value);
    }

    [Fact]
    public async Task Config_HasFiveClustersEachWithSingleDestinationD1()
    {
        await using var factory = new WebApplicationFactory<Program>();

        var config = GetProxyConfig(factory);

        string[] expectedClusterIds = ["brokerage", "identity", "property", "review", "sales"];
        Assert.Equal(expectedClusterIds, config.Clusters.Select(c => c.ClusterId).Order());
        Assert.All(config.Clusters, cluster =>
        {
            Assert.NotNull(cluster.Destinations);
            Assert.Equal("d1", Assert.Single(cluster.Destinations).Key);
        });
    }

    // Building the host loads the "ReverseProxy" section; reading the config does not touch the network.
    private static IProxyConfig GetProxyConfig(WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
}
