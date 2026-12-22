using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Tests;

// /auth/* is limited per client IP; other routes and CORS preflights are not.
public class RateLimitingTests
{
    private const string IpA = "10.0.0.1";
    private const string IpB = "10.0.0.2";

    // Identity points at the fake backend, and the test header sets the client IP.
    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, WebApplication backend) =>
        GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?>
            {
                ["ReverseProxy:Clusters:identity:Destinations:d1:Address"] = backend.Urls.Single() + "/",
            })
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter, FakeRemoteIpStartupFilter>()))
            .CreateClient();

    // ip == null sends no test header, so the gateway sees an unknown client.
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string? ip)
    {
        using var request = new HttpRequestMessage(method, path);
        if (ip is not null)
        {
            request.Headers.Add(FakeRemoteIpStartupFilter.HeaderName, ip);
        }

        if (method == HttpMethod.Post)
        {
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        }

        return await client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string? ip) =>
        SendAsync(client, HttpMethod.Post, "/auth/login", ip);

    private static async Task<HttpResponseMessage> PreflightAsync(HttpClient client, string ip)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/auth/login");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add(FakeRemoteIpStartupFilter.HeaderName, ip);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Login_OverLimit_Returns429WithRetryAfterAndProblemDetails_OtherRoutesNotLimited()
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(_ => Task.CompletedTask);
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backend);

            for (var i = 0; i < 10; i++)
            {
                using var ok = await LoginAsync(client, IpA);
                Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            }

            using var response = await LoginAsync(client, IpA);

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            var retryAfter = Assert.Single(response.Headers.GetValues("Retry-After"));
            Assert.True(int.TryParse(retryAfter, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds));
            Assert.InRange(seconds, 1, 60);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(429, body.RootElement.GetProperty("status").GetInt32());
            Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("title").GetString()));
            Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("traceId").GetString()));

            for (var i = 0; i < 5; i++)
            {
                using var other = await SendAsync(client, HttpMethod.Get, "/users/1", IpA);
                Assert.Equal(HttpStatusCode.OK, other.StatusCode);
            }
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task SecondClientIp_KeepsItsOwnBudget()
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(_ => Task.CompletedTask);
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backend);

            for (var i = 0; i < 10; i++)
            {
                using var okA = await LoginAsync(client, IpA);
                Assert.Equal(HttpStatusCode.OK, okA.StatusCode);
            }

            using (var limitedA = await LoginAsync(client, IpA))
            {
                Assert.Equal(HttpStatusCode.TooManyRequests, limitedA.StatusCode);
            }

            for (var i = 0; i < 10; i++)
            {
                using var okB = await LoginAsync(client, IpB);
                Assert.Equal(HttpStatusCode.OK, okB.StatusCode);
            }

            using var limitedB = await LoginAsync(client, IpB);
            Assert.Equal(HttpStatusCode.TooManyRequests, limitedB.StatusCode);
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task Preflight_IsNotCountedAndNeverLimited()
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(_ => Task.CompletedTask);
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backend);

            for (var i = 0; i < 5; i++)
            {
                using var preflight = await PreflightAsync(client, IpA);
                Assert.Equal(HttpStatusCode.NoContent, preflight.StatusCode);
            }

            for (var i = 0; i < 10; i++)
            {
                using var ok = await LoginAsync(client, IpA);
                Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            }

            using var limited = await LoginAsync(client, IpA);
            Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task UnknownClientIp_SharesOneBudget()
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(_ => Task.CompletedTask);
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = CreateClient(factory, backend);

            for (var i = 0; i < 10; i++)
            {
                using var ok = await LoginAsync(client, null);
                Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            }

            using var limited = await LoginAsync(client, null);
            Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public void OnlyAuthRoute_HasAuthRateLimiterPolicy()
    {
        using var factory = new WebApplicationFactory<Program>();

        var routes = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig().Routes;

        Assert.Equal("auth", Assert.Single(routes, r => r.RouteId == "auth").RateLimiterPolicy);
        Assert.All(routes.Where(r => r.RouteId != "auth"), r => Assert.Null(r.RateLimiterPolicy));
    }
}
