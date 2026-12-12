using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Gateway.Api.Middleware;
using Gateway.Api.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Tests;

// /api/auth/* is limited per client IP; other routes and CORS preflights are not.
public class RateLimitingTests
{
    private const string CorrelationHeader = "X-Correlation-Id";
    private const string IpA = "10.0.0.1";
    private const string IpB = "10.0.0.2";

    // Identity points at the fake backend, the auth limit is 2, and the test header sets the client IP.
    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, WebApplication backend) =>
        GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?>
            {
                ["ReverseProxy:Clusters:identity:Destinations:d1:Address"] = backend.Urls.Single() + "/",
                ["RateLimiting:Auth:PermitLimit"] = "2",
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
        SendAsync(client, HttpMethod.Post, "/api/auth/login", ip);

    private static async Task<HttpResponseMessage> PreflightAsync(HttpClient client, string ip)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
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

            for (var i = 0; i < 2; i++)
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
            Assert.Equal(
                Assert.Single(response.Headers.GetValues(CorrelationHeader)),
                body.RootElement.GetProperty("correlationId").GetString());

            for (var i = 0; i < 5; i++)
            {
                using var other = await SendAsync(client, HttpMethod.Get, "/api/users/1", IpA);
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

            for (var i = 0; i < 2; i++)
            {
                using var okA = await LoginAsync(client, IpA);
                Assert.Equal(HttpStatusCode.OK, okA.StatusCode);
            }

            using (var limitedA = await LoginAsync(client, IpA))
            {
                Assert.Equal(HttpStatusCode.TooManyRequests, limitedA.StatusCode);
            }

            for (var i = 0; i < 2; i++)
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

            for (var i = 0; i < 2; i++)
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

            for (var i = 0; i < 2; i++)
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

    [Theory]
    [InlineData("RateLimiting:Auth:PermitLimit", "0")]
    [InlineData("RateLimiting:Auth:PermitLimit", "-1")]
    [InlineData("RateLimiting:Auth:WindowSeconds", "0")]
    [InlineData("RateLimiting:Auth:WindowSeconds", "-5")]
    public void Startup_WithNonPositiveRateLimit_Fails(string key, string value)
    {
        using var factory = new WebApplicationFactory<Program>();
        var configured = GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?> { [key] = value });

        var exception = Record.Exception(() => configured.CreateClient());

        Assert.NotNull(exception);
        Assert.Contains("RateLimiting:Auth", exception.ToString());
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(200, 1)]
    [InlineData(1000, 1)]
    [InlineData(1001, 2)]
    [InlineData(60000, 60)]
    public void GetRetryAfterSeconds_RoundsUpWithMinimumOne(int milliseconds, int expected)
    {
        Assert.Equal(expected, RateLimitRejectionHandler.GetRetryAfterSeconds(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void Options_FromAppSettings_Are10Per60Seconds()
    {
        using var factory = new WebApplicationFactory<Program>();

        var options = factory.Services.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;

        Assert.Equal(10, options.PermitLimit);
        Assert.Equal(60, options.WindowSeconds);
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
