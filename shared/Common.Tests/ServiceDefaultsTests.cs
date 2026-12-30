using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RealEstate.Common.Authentication;

namespace RealEstate.Common.Tests;

public class ServiceDefaultsTests
{
    [Fact]
    public async Task Health_AnswersWithoutToken()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ValidToken_IsAcceptedAndClaimsAreRead()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client(TestApp.CreateToken(RealEstateRoles.Broker)).GetAsync("/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(TestApp.UserId, json.RootElement.GetProperty("id").GetString());
        Assert.Equal("ana@example.com", json.RootElement.GetProperty("email").GetString());
        Assert.Equal("Broker", json.RootElement.GetProperty("role").GetString());
    }

    [Fact]
    public async Task NoToken_Returns401ProblemDetails()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client().GetAsync("/me");

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    public static TheoryData<string, string> BadTokens => new()
    {
        { "wrong key", TestApp.CreateToken(key: "another-signing-key-that-is-at-least-32-chars") },
        { "wrong issuer", TestApp.CreateToken(issuer: "someone-else") },
        { "wrong audience", TestApp.CreateToken(audience: "other-app") },
        { "expired", TestApp.CreateToken(expires: DateTime.UtcNow.AddMinutes(-5)) },
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task BadToken_Returns401(string reason, string token)
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client(token).GetAsync("/me");

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, reason);
    }

    [Fact]
    public async Task WrongRole_Returns403ProblemDetails()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client(TestApp.CreateToken(RealEstateRoles.Buyer)).GetAsync("/sellers-only");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AllowedRole_IsLetThrough()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client(TestApp.CreateToken(RealEstateRoles.Seller)).GetAsync("/sellers-only");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnhandledException_Returns500ProblemDetailsWithoutDetails()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client().GetAsync("/boom");

        var body = await AssertProblemAsync(response, HttpStatusCode.InternalServerError);
        Assert.DoesNotContain("secret detail", body);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("too-short")]
    public async Task MissingOrShortKey_StopsTheServiceAtStartup(string? key)
    {
        var error = await Assert.ThrowsAsync<OptionsValidationException>(() => TestApp.StartAsync(key: key));

        Assert.Contains("SigningKey", error.Message);
    }

    [Fact]
    public async Task Development_PublishesApiDescriptionWithBearerScheme()
    {
        await using var app = await TestApp.StartAsync("Development");
        var client = app.Client();

        using var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var scheme = json.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var paths = json.RootElement.GetProperty("paths");
        Assert.True(paths.GetProperty("/me").GetProperty("get").TryGetProperty("security", out _));
        Assert.False(paths.GetProperty("/boom").GetProperty("get").TryGetProperty("security", out _));

        // Scalar redirects /api to /api/, which serves the page.
        using var page = await client.GetAsync("/api/");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Fact]
    public async Task Production_HidesApiDescription()
    {
        await using var app = await TestApp.StartAsync();

        using var response = await app.Client().GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<string> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal((int)expected, json.RootElement.GetProperty("status").GetInt32());
        return body;
    }
}
