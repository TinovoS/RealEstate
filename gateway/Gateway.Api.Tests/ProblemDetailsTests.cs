using System.Net;
using System.Text.Json;
using Gateway.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Api.Tests;

// Errors the gateway produces come back as ProblemDetails; backend responses pass through unchanged.
public class ProblemDetailsTests
{
    private const string HeaderName = "X-Correlation-Id";

    // Asserts a gateway ProblemDetails body and returns the raw body for further checks.
    private static async Task<string> AssertProblemDetailsAsync(HttpResponseMessage response, int expectedStatus)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal(expectedStatus, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
        Assert.Equal(
            Assert.Single(response.Headers.GetValues(HeaderName)),
            json.RootElement.GetProperty("correlationId").GetString());
        return body;
    }

    private sealed class StubForwarderError(ForwarderError error) : IForwarderErrorFeature
    {
        public ForwarderError Error => error;

        public Exception? Exception => null;
    }

    private static Endpoint CreateEndpoint() => new(_ => Task.CompletedTask, EndpointMetadataCollection.Empty, "test");

    [Theory]
    [InlineData("/api/nepostoji")]
    [InlineData("/nepostoji")]
    public async Task UnknownPath_ReturnsProblemDetailsWithCorrelationId(string path)
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemDetailsAsync(response, 404);
    }

    [Fact]
    public async Task Request_WhenServiceIsDown_ReturnsProblemDetailsWithoutExceptionText()
    {
        var port = GatewayTestHelpers.GetUnusedLoopbackPort();
        await using var factory = new WebApplicationFactory<Program>();
        using var client = GatewayTestHelpers
            .WithClusterAddress(factory, "property", $"http://127.0.0.1:{port}/")
            .CreateClient();

        using var response = await client.GetAsync("/api/properties");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var body = await AssertProblemDetailsAsync(response, 502);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refused", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    public async Task BackendEmptyError_PassesThroughUnchanged(int status)
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(context =>
        {
            context.Response.StatusCode = status;
            return Task.CompletedTask;
        });
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers
                .WithClusterAddress(factory, "identity", backend.Urls.Single() + "/")
                .CreateClient();

            using var response = await client.GetAsync("/api/users/1");

            Assert.Equal(status, (int)response.StatusCode);
            Assert.Equal("", await response.Content.ReadAsStringAsync());
            Assert.NotEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Fact]
    public async Task BackendJsonResponse_PassesThroughUnchanged()
    {
        await using var backend = await GatewayTestHelpers.StartFakeBackendAsync(context =>
            context.Response.WriteAsJsonAsync(new { name = "test" }));
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            using var client = GatewayTestHelpers
                .WithClusterAddress(factory, "identity", backend.Urls.Single() + "/")
                .CreateClient();

            using var response = await client.GetAsync("/api/users/1");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
            Assert.Equal("{\"name\":\"test\"}", await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await backend.StopAsync();
        }
    }

    [Theory]
    [InlineData(ForwarderError.Request)]
    [InlineData(ForwarderError.RequestTimedOut)]
    [InlineData(ForwarderError.NoAvailableDestinations)]
    public void IsGatewayError_WithProxyError_ReturnsTrue(ForwarderError error)
    {
        var context = new DefaultHttpContext();
        context.SetEndpoint(CreateEndpoint());
        context.Features.Set<IForwarderErrorFeature>(new StubForwarderError(error));

        Assert.True(GatewayErrorHandler.IsGatewayError(context));
    }

    [Fact]
    public void IsGatewayError_WithoutEndpoint_ReturnsTrue() =>
        Assert.True(GatewayErrorHandler.IsGatewayError(new DefaultHttpContext()));

    [Fact]
    public void IsGatewayError_WithMatchedRouteAndNoProxyError_ReturnsFalse()
    {
        var context = new DefaultHttpContext();
        context.SetEndpoint(CreateEndpoint());

        Assert.False(GatewayErrorHandler.IsGatewayError(context));
    }
}
