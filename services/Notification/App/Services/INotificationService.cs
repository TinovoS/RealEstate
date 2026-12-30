using Notification.App.DTOs;

namespace Notification.App.Services;

/// <summary>Sends notifications to users.</summary>
public interface INotificationService
{
    /// <summary>Checks the request and sends the email.</summary>
    /// <exception cref="Core.Exceptions.BusinessRuleViolationException">The request breaks a rule.</exception>
    /// <exception cref="Core.Exceptions.EmailDeliveryException">The mail server could not take the message.</exception>
    Task SendEmailAsync(SendEmailRequest request, CancellationToken cancellationToken);
}
