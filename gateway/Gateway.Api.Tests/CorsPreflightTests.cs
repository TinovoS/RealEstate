using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Api.Tests;

// CORS preflight is answered by the gateway itself; the request never reaches a service.
public class CorsPreflightTests
{
    [Fact]
    public async Task Preflight_FromAllowedOrigin_ReturnsAllowOriginWithoutCredentials()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var request = CreatePreflightRequest("http://localhost:4200");

        using var response = await client.SendAsync(request);

        // 204 proves the gateway answered; a forwarded request would end in 502 (no Identity is running).
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("http://localhost:4200", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.False(response.Headers.TryGetValues("Access-Control-Allow-Credentials", out _));
    }

    [Fact]
    public async Task Preflight_FromUnknownOrigin_ReturnsNoAllowOrigin()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var request = CreatePreflightRequest("http://evil.example");

        using var response = await client.SendAsync(request);

        // Still answered by the gateway (204), just without permission for this origin.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(response.Headers.TryGetValues("Access-Control-Allow-Origin", out _));
    }

    [Fact]
    public async Task Preflight_FromOriginConfiguredInTest_ReturnsThatOrigin()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = GatewayTestHelpers.WithSettings(
            factory, new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = "http://frontend.test" }).CreateClient();
        using var request = CreatePreflightRequest("http://frontend.test");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("http://frontend.test", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    private static HttpRequestMessage CreatePreflightRequest(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }
}
