using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Tests;

// Errors the gateway produces come back as ProblemDetails; backend responses pass through unchanged.
public class ProblemDetailsTests
{
    // Asserts a gateway ProblemDetails body and returns the raw body for further checks.
    private static async Task<string> AssertProblemDetailsAsync(HttpResponseMessage response, int expectedStatus)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal(expectedStatus, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
        return body;
    }

    [Fact]
    public async Task UnknownPath_ReturnsProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemDetailsAsync(response, 404);
    }

    [Fact]
    public async Task UnknownPath_WhenClientAcceptsOnlyHtml_ReturnsPlainText404()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        using var response = await client.GetAsync("/missing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Request_WhenServiceIsDown_ReturnsProblemDetailsWithoutExceptionText()
    {
        var port = GatewayTestHelpers.GetUnusedLoopbackPort();
        await using var factory = new WebApplicationFactory<Program>();
        using var client = GatewayTestHelpers
            .WithClusterAddress(factory, "property", $"http://127.0.0.1:{port}/")
            .CreateClient();

        using var response = await client.GetAsync("/properties");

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

            using var response = await client.GetAsync("/users/1");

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

            using var response = await client.GetAsync("/users/1");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
            Assert.Equal("{\"name\":\"test\"}", await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await backend.StopAsync();
        }
    }
}
