using MassTransit;
using Notification.App.Services;
using RealEstate.Contracts.Events;

namespace Notification.Api.Consumers;

/// <summary>
/// Takes the events that need an email from RabbitMQ (queue <c>notification-event-email</c>) and hands them to the App layer.
/// If sending fails, MassTransit tries again (1 s, 5 s, 15 s), then moves the message to <c>notification-event-email_error</c>.
/// </summary>
public sealed class EventEmailConsumer(IEventEmailService emails) :
    IConsumer<ContactExchanged>,
    IConsumer<BrokerContractSigned>,
    IConsumer<AuctionClosed>,
    IConsumer<SaleFollowUpDue>,
    IConsumer<EmailVerificationRequested>
{
    public Task Consume(ConsumeContext<ContactExchanged> context) => emails.SendAsync(context.Message, context.CancellationToken);

    public Task Consume(ConsumeContext<BrokerContractSigned> context) => emails.SendAsync(context.Message, context.CancellationToken);

    public Task Consume(ConsumeContext<AuctionClosed> context) => emails.SendAsync(context.Message, context.CancellationToken);

    public Task Consume(ConsumeContext<SaleFollowUpDue> context) => emails.SendAsync(context.Message, context.CancellationToken);

    public Task Consume(ConsumeContext<EmailVerificationRequested> context) => emails.SendAsync(context.Message, context.CancellationToken);
}
