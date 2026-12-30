using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Tests;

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
    [InlineData("/auth/{**catch-all}", "identity")]
    [InlineData("/users/{**catch-all}", "identity")]
    [InlineData("/brokers/{**catch-all}", "identity")]
    [InlineData("/properties/{**catch-all}", "property")]
    [InlineData("/broker-offers/{**catch-all}", "brokerage")]
    [InlineData("/contracts/{**catch-all}", "brokerage")]
    [InlineData("/brokerage/{**catch-all}", "brokerage")]
    [InlineData("/bids/{**catch-all}", "sales")]
    [InlineData("/transactions/{**catch-all}", "sales")]
    [InlineData("/auctions/{**catch-all}", "sales")]
    [InlineData("/reviews/{**catch-all}", "review")]
    public async Task Route_TargetsExpectedClusterWithoutTransforms(string path, string clusterId)
    {
        await using var factory = new WebApplicationFactory<Program>();

        var config = GetProxyConfig(factory);

        var route = Assert.Single(config.Routes, r => r.Match.Path == path);
        Assert.Equal(clusterId, route.ClusterId);
        Assert.Null(route.Transforms);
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
