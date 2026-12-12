using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Api.Tests;

// Endpoints the gateway answers itself, without any downstream service.
public class GatewayEndpointTests
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnknownPath_ReturnsNotFound()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        // No route matches this path, so the gateway answers 404 without forwarding.
        using var response = await client.GetAsync("/api/nepostoji");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
