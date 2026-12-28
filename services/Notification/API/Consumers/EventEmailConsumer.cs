using Notification.App.Services;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

namespace Notification.Api.Consumers;

/// <summary>Sends the emails for an event.</summary>
public sealed class EventEmailConsumer(IEventEmailService emails) :
    IEventConsumer<ContactExchanged>,
    IEventConsumer<BrokerContractSigned>,
    IEventConsumer<AuctionClosed>,
    IEventConsumer<SaleFollowUpDue>,
    IEventConsumer<EmailVerificationRequested>
{
    public Task ConsumeAsync(ContactExchanged e, CancellationToken cancellationToken) => emails.SendAsync(e, cancellationToken);

    public Task ConsumeAsync(BrokerContractSigned e, CancellationToken cancellationToken) => emails.SendAsync(e, cancellationToken);

    public Task ConsumeAsync(AuctionClosed e, CancellationToken cancellationToken) => emails.SendAsync(e, cancellationToken);

    public Task ConsumeAsync(SaleFollowUpDue e, CancellationToken cancellationToken) => emails.SendAsync(e, cancellationToken);

    public Task ConsumeAsync(EmailVerificationRequested e, CancellationToken cancellationToken) => emails.SendAsync(e, cancellationToken);
}
