using System.Net;
using Gateway.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gateway.Api.Tests;

// Every request carries one X-Correlation-Id from the client or the gateway, and backend, response and logs see the same value.
public class CorrelationIdTests
{
    private const string HeaderName = "X-Correlation-Id";

    // The response body is the header value the backend received.
    private static Task<WebApplication> StartEchoBackendAsync() =>
        GatewayTestHelpers.StartFakeBackendAsync(context =>
            context.Response.WriteAsync(context.Request.Headers[HeaderName].ToString()));

    private static string GetSingleCorrelationId(HttpResponseMessage response) =>
        Assert.Single(response.Headers.GetValues(HeaderName));

    private static void AssertIsGuid(string value) =>
        Assert.True(Guid.TryParseExact(value, "D", out _), $"'{value}' is not a GUID in D format.");

    public static TheoryData<string> InvalidIds => new() { new string('a', 129), "abc 123", "abc;123", "<script>" };

    public static TheoryData<string?> InvalidValues =>
        new() { null, "", new string('a', 129), "abc 123", "abc\r\n123", "abc\n123", "abc;123", "äbc" };

    public static TheoryData<string> ValidValues =>
        new() { "a", "abc-123", "A.b_c:d-1", "3f2504e0-4f89-11d3-9a0c-0305e82c3301", new string('a', 128) };

    [Fact]
    public async Task Request_WithValidCorrelationId_ForwardsAndReturnsSameValue()
    {
        await using var backend = await StartEchoBackendAsync();
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers
                .WithClusterAddress(factory, "identity", backend.Urls.Single() + "/")
                .CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/1");
            request.Headers.TryAddWithoutValidation(HeaderName, "abc-123");

            using var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("abc-123", await response.Content.ReadAsStringAsync());
            Assert.Equal("abc-123", GetSingleCorrelationId(response));
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task Request_WithoutCorrelationId_GeneratesGuidSeenByBackend()
    {
        await using var backend = await StartEchoBackendAsync();
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers
                .WithClusterAddress(factory, "identity", backend.Urls.Single() + "/")
                .CreateClient();

            using var response = await client.GetAsync("/api/users/1");

            var id = GetSingleCorrelationId(response);
            AssertIsGuid(id);
            Assert.Equal(id, await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Theory]
    [MemberData(nameof(InvalidIds))]
    public async Task Request_WithInvalidCorrelationId_GetsNewGuid(string invalid)
    {
        await using var backend = await StartEchoBackendAsync();
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers
                .WithClusterAddress(factory, "identity", backend.Urls.Single() + "/")
                .CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/1");
            request.Headers.TryAddWithoutValidation(HeaderName, invalid);

            using var response = await client.SendAsync(request);

            var id = GetSingleCorrelationId(response);
            AssertIsGuid(id);
            Assert.NotEqual(invalid, id);
            Assert.Equal(id, await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void IsValid_WithInvalidValue_ReturnsFalse(string? value) =>
        Assert.False(CorrelationIdMiddleware.IsValid(value));

    [Theory]
    [MemberData(nameof(ValidValues))]
    public void IsValid_WithValidValue_ReturnsTrue(string value) =>
        Assert.True(CorrelationIdMiddleware.IsValid(value));

    [Fact]
    public async Task UnknownPath_ReturnsCorrelationIdHeader()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/nepostoji");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertIsGuid(GetSingleCorrelationId(response));
    }

    [Fact]
    public async Task Request_WhenServiceIsDown_ReturnsCorrelationIdHeader()
    {
        var port = GatewayTestHelpers.GetUnusedLoopbackPort();
        await using var factory = new WebApplicationFactory<Program>();
        using var client = GatewayTestHelpers
            .WithClusterAddress(factory, "property", $"http://127.0.0.1:{port}/")
            .CreateClient();

        using var response = await client.GetAsync("/api/properties");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        AssertIsGuid(GetSingleCorrelationId(response));
    }

    [Fact]
    public async Task Preflight_ReturnsCorrelationIdHeader()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertIsGuid(GetSingleCorrelationId(response));
    }

    [Fact]
    public async Task Request_LogsWithCorrelationIdScope()
    {
        var logs = new CapturingLoggerProvider();
        await using var backend = await StartEchoBackendAsync();
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers
                .WithClusterAddress(factory, "identity", backend.Urls.Single() + "/")
                .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<ILoggerProvider>(logs);

                    // The provider-specific filter captures every level, whatever appsettings says.
                    services.Configure<LoggerFilterOptions>(options =>
                        options.AddFilter<CapturingLoggerProvider>(null, LogLevel.Trace));
                }))
                .CreateClient();

            using var response = await client.GetAsync("/api/users/1");

            var id = GetSingleCorrelationId(response);
            Assert.True(logs.HasScopeValue("CorrelationId", id));
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task CorsActualRequest_FromAllowedOrigin_ExposesCorrelationIdAndRetryAfter()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", "http://localhost:4200");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Expose-Headers", out var values));
        var names = values.SelectMany(v => v.Split(',')).Select(n => n.Trim()).ToList();
        Assert.Contains("X-Correlation-Id", names, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Retry-After", names, StringComparer.OrdinalIgnoreCase);
    }
}
