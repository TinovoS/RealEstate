using RealEstate.Contracts.Events;

namespace Notification.App.Services;

/// <summary>Sends the emails that belong to an event (see <c>Templates/EventEmailTemplates</c>).</summary>
public interface IEventEmailService
{
    Task SendAsync(ContactExchanged e, CancellationToken cancellationToken);

    Task SendAsync(BrokerContractSigned e, CancellationToken cancellationToken);

    Task SendAsync(AuctionClosed e, CancellationToken cancellationToken);

    Task SendAsync(SaleFollowUpDue e, CancellationToken cancellationToken);

    Task SendAsync(EmailVerificationRequested e, CancellationToken cancellationToken);
}
