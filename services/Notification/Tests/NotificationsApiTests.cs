using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Notification.Core.Exceptions;
using Notification.Core.Interfaces;

namespace Notification.Tests;

/// <summary>The whole service in memory, with a fake sender instead of SMTP.</summary>
public sealed class NotificationsApiTests : IDisposable
{
    private readonly FakeEmailSender sender = new();
    private readonly WebApplicationFactory<Program> factory;

    public NotificationsApiTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailSender>(sender))));
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SendEmail_ValidRequest_Returns204AndSends()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/notifications/email",
            new { to = "ana@example.com", subject = "Welcome", body = "Your account is ready." });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var message = Assert.Single(sender.Sent);
        Assert.Equal("ana@example.com", message.To);
    }

    [Fact]
    public async Task SendEmail_BrokenRules_Returns400WithErrorsPerField()
    {
        var response = await factory.CreateClient().PostAsJsonAsync(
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
        var response = await factory.CreateClient().PostAsJsonAsync(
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

        var response = await factory.CreateClient().PostAsJsonAsync(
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

    private static async Task<List<string>> ReadErrorsAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
    }
}
