using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Gateway.Api.Tests;

// Requests that the gateway really forwards. YARP's outgoing call uses real sockets,
// so backends here are real loopback addresses, never ports 5001-5004.
public class ProxyForwardingTests
{
    [Fact]
    public async Task Request_WhenServiceIsDown_ReturnsBadGateway()
    {
        var port = GetUnusedLoopbackPort();
        await using var factory = new WebApplicationFactory<Program>();
        // The derived factory is disposed together with its parent.
        using var client = WithClusterAddress(factory, "property", $"http://127.0.0.1:{port}/").CreateClient();

        // Nobody listens on the port, so the connection is refused at once and YARP answers 502.
        using var response = await client.GetAsync("/api/properties");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task Request_IsForwardedWithoutApiPrefix_KeepingQueryAndAuthorization()
    {
        // Fake backend on a real Kestrel socket that echoes what it received.
        var backendBuilder = WebApplication.CreateSlimBuilder();
        backendBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var backend = backendBuilder.Build();
        backend.Run(context => context.Response.WriteAsJsonAsync(new
        {
            path = context.Request.Path.Value,
            query = context.Request.QueryString.Value,
            authorization = context.Request.Headers.Authorization.ToString(),
        }));
        await backend.StartAsync();
        try
        {
            // After start, Urls holds the address with the port Kestrel actually bound.
            var backendAddress = backend.Urls.Single();
            await using var factory = new WebApplicationFactory<Program>();
            // The derived factory is disposed together with its parent.
            using var client = WithClusterAddress(factory, "identity", backendAddress + "/").CreateClient();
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

    // Points one cluster's only destination at another address for this test only.
    private static WebApplicationFactory<Program> WithClusterAddress(
        WebApplicationFactory<Program> factory, string clusterId, string address) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ReverseProxy:Clusters:{clusterId}:Destinations:d1:Address"] = address,
            })));

    // Binds port 0 to get a free port from the OS, then releases it so nothing listens there.
    private static int GetUnusedLoopbackPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }
}
