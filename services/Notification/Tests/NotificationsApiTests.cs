using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Notification.Api.Security;
using Notification.Core.Exceptions;
using Notification.Core.Interfaces;

namespace Notification.Tests;

/// <summary>The whole service in memory, with a fake sender instead of SMTP.</summary>
public sealed class NotificationsApiTests : IDisposable
{
    private const string TestKey = "test-notification-key-0123456789abcdef";

    private readonly FakeEmailSender sender = new();
    private readonly WebApplicationFactory<Program> factory;

    public NotificationsApiTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("ApiKey:Key", TestKey)
            .ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IEmailSender>(sender));

                // In-memory bus instead of RabbitMQ, so the tests need no broker.
                services.AddMassTransitTestHarness();
            }));
    }

    public void Dispose() => factory.Dispose();

    // A client that sends the right key, like another service would.
    private HttpClient CreateClientWithKey()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyOptions.HeaderName, TestKey);
        return client;
    }

    [Fact]
    public async Task Health_WithoutKey_ReturnsHealthy()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SendEmail_ValidRequest_Returns204AndSends()
    {
        var response = await CreateClientWithKey().PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome", body = "Your account is ready." });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var message = Assert.Single(sender.Sent);
        Assert.Equal("ana@example.com", message.To);
    }

    [Fact]
    public async Task SendEmail_BrokenRules_Returns400WithErrorsPerField()
    {
        var response = await CreateClientWithKey().PostAsJsonAsync(
            "/notifications/email",
            new { to = "not-an-address", subject = "", body = "Text" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = await ReadErrorsAsync(response);
        Assert.Equal(["Subject", "To"], errors.Order());
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task SendEmail_MissingField_Returns400()
    {
        var response = await CreateClientWithKey().PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Body", await ReadErrorsAsync(response));
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task SendEmail_MailServerDown_Returns503()
    {
        sender.FailWith = new EmailDeliveryException("The mail server could not take the message.");

        var response = await CreateClientWithKey().PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome", body = "Text" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("The mail server could not take the message.", problem.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public void Startup_MissingSenderAddress_Fails()
    {
        using var broken = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Smtp:FromAddress", ""));

        var exception = Assert.Throws<OptionsValidationException>(() => broken.CreateClient());
        Assert.Contains("FromAddress", exception.Message);
    }

    [Fact]
    public async Task SendEmail_WithoutKey_Returns401AndSendsNothing()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome", body = "Text" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(ApiKeyMiddleware.ProblemTitle, problem.RootElement.GetProperty("title").GetString());
        Assert.Empty(sender.Sent);
    }

    [Theory]
    [InlineData("wrong-notification-key-0123456789abcdef")]
    [InlineData("test-notification-key-0123456789abcde")]
    [InlineData("")]
    public async Task SendEmail_WrongKey_Returns401AndSendsNothing(string key)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation(ApiKeyOptions.HeaderName, key);

        var response = await client.PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome", body = "Text" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task SendEmail_KeySentTwice_Returns401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyOptions.HeaderName, [TestKey, TestKey]);

        var response = await client.PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome", body = "Text" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(sender.Sent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short-key")]
    public void Startup_MissingOrShortApiKey_Fails(string key)
    {
        using var broken = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ApiKey:Key", key));

        var exception = Assert.Throws<OptionsValidationException>(() => broken.CreateClient());
        Assert.Contains("Key", exception.Message);
    }

    private static async Task<List<string>> ReadErrorsAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
    }
}
