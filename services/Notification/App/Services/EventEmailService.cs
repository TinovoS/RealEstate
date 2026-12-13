using Notification.App.DTOs;
using Notification.App.Templates;
using RealEstate.Contracts.Events;

namespace Notification.App.Services;

/// <inheritdoc />
public sealed class EventEmailService(INotificationService notifications, EventEmailTemplates templates) : IEventEmailService
{
    public Task SendAsync(ContactExchanged e, CancellationToken cancellationToken) =>
        SendAllAsync(templates.For(e), cancellationToken);

    public Task SendAsync(BrokerContractSigned e, CancellationToken cancellationToken) =>
        SendAllAsync(templates.For(e), cancellationToken);

    public Task SendAsync(AuctionClosed e, CancellationToken cancellationToken) =>
        SendAllAsync(templates.For(e), cancellationToken);

    public Task SendAsync(SaleFollowUpDue e, CancellationToken cancellationToken) =>
        SendAllAsync(templates.For(e), cancellationToken);

    public Task SendAsync(EmailVerificationRequested e, CancellationToken cancellationToken) =>
        SendAllAsync(templates.For(e), cancellationToken);

    // One message per recipient. If one fails, the event is tried again later, so the others may arrive twice.
    private async Task SendAllAsync(IReadOnlyList<SendEmailRequest> emails, CancellationToken cancellationToken)
    {
        foreach (var email in emails)
        {
            await notifications.SendEmailAsync(email, cancellationToken);
        }
    }
}
