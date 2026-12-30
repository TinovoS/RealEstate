using Notification.App.DTOs;
using Notification.App.Services;
using Notification.Core.Exceptions;

namespace Notification.Tests;

public sealed class NotificationServiceTests
{
    [Fact]
    public async Task SendEmailAsync_ValidRequest_PassesMessageToSender()
    {
        var sender = new FakeEmailSender();
        var service = new NotificationService(sender);

        await service.SendEmailAsync(
            new SendEmailRequest("ana@example.com", "Welcome", "Your account is ready."),
            CancellationToken.None);

        var message = Assert.Single(sender.Sent);
        Assert.Equal("ana@example.com", message.To);
        Assert.Equal("Welcome", message.Subject);
        Assert.Equal("Your account is ready.", message.Body);
    }

    [Fact]
    public async Task SendEmailAsync_InvalidRequest_SendsNothing()
    {
        var sender = new FakeEmailSender();
        var service = new NotificationService(sender);

        await Assert.ThrowsAsync<BusinessRuleViolationException>(() => service.SendEmailAsync(
            new SendEmailRequest("not-an-address", "Welcome", "Body"),
            CancellationToken.None));

        Assert.Empty(sender.Sent);
    }
}
