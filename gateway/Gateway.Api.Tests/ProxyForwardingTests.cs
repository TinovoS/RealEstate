using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Api.Tests;

// Requests that the gateway really forwards. YARP's outgoing call uses real sockets,
// so backends here are real loopback addresses, never ports 5001-5004.
public class ProxyForwardingTests
{
    [Fact]
    public async Task Request_WhenServiceIsDown_ReturnsBadGateway()
    {
        var port = GatewayTestHelpers.GetUnusedLoopbackPort();
        await using var factory = new WebApplicationFactory<Program>();
        // The derived factory is disposed together with its parent.
        using var client = GatewayTestHelpers.WithClusterAddress(factory, "property", $"http://127.0.0.1:{port}/").CreateClient();

        // Nobody listens on the port, so the connection is refused at once and YARP answers 502.
        using var response = await client.GetAsync("/api/properties");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task Request_IsForwardedWithoutApiPrefix_KeepingQueryAndAuthorization()
    {
        // Fake backend on a real Kestrel socket that echoes what it received.
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(context => context.Response.WriteAsJsonAsync(new
        {
            path = context.Request.Path.Value,
            query = context.Request.QueryString.Value,
            authorization = context.Request.Headers.Authorization.ToString(),
        }));
        try
        {
            // After start, Urls holds the address with the port Kestrel actually bound.
            var backendAddress = backend.Urls.Single();
            await using var factory = new WebApplicationFactory<Program>();
            // The derived factory is disposed together with its parent.
            using var client = GatewayTestHelpers.WithClusterAddress(factory, "identity", backendAddress + "/").CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/42?x=1");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "test-token");

            using var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var received = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("/users/42", received.GetProperty("path").GetString());
            Assert.Equal("?x=1", received.GetProperty("query").GetString());
            Assert.Equal("Bearer test-token", received.GetProperty("authorization").GetString());
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Theory]
    [InlineData("sales", "/api/auctions/7/bids", "/auctions/7/bids")]
    [InlineData("review", "/api/reviews?brokerId=3", "/reviews")]
    public async Task NewRoutes_AreForwardedToTheirCluster(string clusterId, string requestPath, string expectedPath)
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(context =>
            context.Response.WriteAsync(context.Request.Path.Value ?? string.Empty));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers.WithClusterAddress(factory, clusterId, backend.Urls.Single() + "/").CreateClient();

            using var response = await client.GetAsync(requestPath);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(expectedPath, await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await backend.StopAsync();
        }
    }
}
