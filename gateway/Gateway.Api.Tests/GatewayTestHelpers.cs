using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Gateway.Api.Tests;

// Shared helpers for gateway integration tests (config overrides, fake backends, closed ports).
internal static class GatewayTestHelpers
{
    // Overrides config for this test only; the derived factory is disposed together with its parent.
    public static WebApplicationFactory<Program> WithSettings(
        WebApplicationFactory<Program> factory, IDictionary<string, string?> settings) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(settings)));

    // Points one cluster's only destination at another address for this test only.
    public static WebApplicationFactory<Program> WithClusterAddress(
        WebApplicationFactory<Program> factory, string clusterId, string address) =>
        WithSettings(factory, new Dictionary<string, string?>
        {
            [$"ReverseProxy:Clusters:{clusterId}:Destinations:d1:Address"] = address,
        });

    // Binds port 0 to get a free port from the OS, then releases it so nothing listens there.
    public static int GetUnusedLoopbackPort()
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

    // Real Kestrel socket on loopback, because YARP's outgoing call cannot reach TestServer.
    // After start, Urls holds the bound port. The caller must stop it and dispose it.
    public static async Task<WebApplication> StartFakeBackendAsync(RequestDelegate handler)
    {
        var backendBuilder = WebApplication.CreateSlimBuilder();
        backendBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        var backend = backendBuilder.Build();
        backend.Run(handler);
        await backend.StartAsync();
        return backend;
    }
}
