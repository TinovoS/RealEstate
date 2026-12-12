using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Api.Tests;

// Edge cases for gateway ProblemDetails: caller-supplied correlation id, clients that do not accept JSON.
public class ProblemDetailsEdgeTests
{
    [Fact]
    public async Task UnknownPath_WithCallerCorrelationId_BodyEchoesSameId()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/nepostoji");
        request.Headers.Add("X-Correlation-Id", "demo-123");

        using var response = await client.SendAsync(request);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("demo-123", json.RootElement.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task UnknownPath_WhenClientAcceptsOnlyHtml_StaysEmpty404WithoutThrowing()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));

        using var response = await client.GetAsync("/nepostoji");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
