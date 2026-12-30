using System.Net;
using System.Text.Json;

namespace Brokerage.Tests;

/// <summary>What every service must have: <c>GET /health</c> for the gateway and errors as ProblemDetails.</summary>
public sealed class HostingTests
{
    [Fact]
    public async Task Health_WithoutToken_ReturnsHealthy()
    {
        using var factory = new BrokerageApiFactory();

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_DatabaseDown_ReturnsUnhealthy()
    {
        using var factory = new BrokerageApiFactory(checkDatabase: true);

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownPath_ReturnsNotFoundProblemDetails()
    {
        using var factory = new BrokerageApiFactory();

        var response = await factory.CreateClient().GetAsync("/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public void Startup_WithoutConnectionString_Fails()
    {
        using var factory = new BrokerageApiFactory().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MainDb", ""));

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("MainDb", error.ToString());
    }
}
