using Notification.App.DTOs;
using Notification.Core.Entities;
using Notification.Core.Interfaces;

namespace Notification.App.Services;

/// <inheritdoc />
public sealed class NotificationService(IEmailSender emailSender) : INotificationService
{
    /// <inheritdoc />
    public async Task SendEmailAsync(SendEmailRequest request, CancellationToken cancellationToken)
    {
        var message = EmailMessage.Create(request.To, request.Subject, request.Body);
        await emailSender.SendAsync(message, cancellationToken);
    }
}
