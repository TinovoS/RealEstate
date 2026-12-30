using Notification.Core.Entities;

namespace Notification.Core.Interfaces;

/// <summary>Sends email. Infrastructure implements it over SMTP.</summary>
public interface IEmailSender
{
    /// <summary>Sends the message.</summary>
    /// <exception cref="Exceptions.EmailDeliveryException">The mail server could not take the message.</exception>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
