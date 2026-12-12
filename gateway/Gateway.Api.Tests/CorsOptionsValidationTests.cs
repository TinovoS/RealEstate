using Microsoft.AspNetCore.Mvc.Testing;

namespace Gateway.Api.Tests;

// An unsafe CORS config must stop the gateway at startup.
public class CorsOptionsValidationTests
{
    [Theory]
    [InlineData("Cors:AllowedOrigins:0", "")]
    [InlineData("Cors:AllowedOrigins:0", "*")]
    [InlineData("Cors:AllowedOrigins:1", "*")]
    public void Startup_WithInvalidAllowedOrigins_Fails(string key, string value)
    {
        using var factory = new WebApplicationFactory<Program>();
        var configured = GatewayTestHelpers.WithSettings(factory, new Dictionary<string, string?> { [key] = value });

        var exception = Record.Exception(() => configured.CreateClient());

        Assert.NotNull(exception);
        // ToString() includes inner exceptions, so the check holds even if the host wraps the OptionsValidationException.
        Assert.Contains("Cors:AllowedOrigins", exception.ToString());
    }
}
