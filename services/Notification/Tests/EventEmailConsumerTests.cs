using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Notification.Api.Consumers;
using Notification.Core.Exceptions;
using Notification.Core.Interfaces;
using RealEstate.Contracts.Events;

namespace Notification.Tests;

/// <summary>The whole service with an in-memory bus: an event goes in, emails come out of the fake sender.</summary>
public sealed class EventEmailConsumerTests : IAsyncLifetime
{
    private readonly FakeEmailSender sender = new();
    private readonly WebApplicationFactory<Program> factory;

    public EventEmailConsumerTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("ApiKey:Key", "test-notification-key-0123456789abcdef")
            .ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IEmailSender>(sender));
                services.AddMassTransitTestHarness();
            }));
    }

    private ITestHarness Harness => factory.Services.GetTestHarness();

    public async Task InitializeAsync() => await Harness.Start();

    public async Task DisposeAsync() => await factory.DisposeAsync();

    [Fact]
    public async Task ContactExchanged_SendsTwoEmails()
    {
        await Harness.Bus.Publish(new ContactExchanged
        {
            PropertyId = Guid.NewGuid(),
            BrokerId = Guid.NewGuid(),
            BrokerEmail = "broker@example.com",
            BuyerId = Guid.NewGuid(),
            BuyerEmail = "buyer@example.com",
        });

        var consumer = Harness.GetConsumerHarness<EventEmailConsumer>();
        Assert.True(await consumer.Consumed.Any<ContactExchanged>());
        Assert.Equal(["broker@example.com", "buyer@example.com"], sender.Sent.Select(message => message.To).Order());
    }

    [Fact]
    public async Task EmailVerificationRequested_SendsTheCode()
    {
        await Harness.Bus.Publish(new EmailVerificationRequested
        {
            UserId = Guid.NewGuid(),
            Email = "ana@example.com",
            Code = "482913",
        });

        Assert.True(await Harness.GetConsumerHarness<EventEmailConsumer>().Consumed.Any<EmailVerificationRequested>());
        var message = Assert.Single(sender.Sent);
        Assert.Contains("482913", message.Body);
    }

    [Fact]
    public async Task MailServerDown_ConsumerFails()
    {
        sender.FailWith = new EmailDeliveryException("The mail server could not take the message.");

        await Harness.Bus.Publish(new AuctionClosed
        {
            AuctionId = Guid.NewGuid(),
            PropertyId = Guid.NewGuid(),
            BrokerEmail = "broker@example.com",
            BidCount = 2,
        });

        // Any() waits until the consumer has run; Select() then reads what happened.
        var consumer = Harness.GetConsumerHarness<EventEmailConsumer>();
        Assert.True(await consumer.Consumed.Any<AuctionClosed>());
        Assert.NotNull(consumer.Consumed.Select<AuctionClosed>().First().Exception);
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task EventWithoutEmail_IsNotConsumed()
    {
        await Harness.Bus.Publish(new SaleFailed { PropertyId = Guid.NewGuid(), BrokerId = Guid.NewGuid() });

        Assert.True(await Harness.Published.Any<SaleFailed>());
        Assert.False(await Harness.GetConsumerHarness<EventEmailConsumer>().Consumed.Any<SaleFailed>());
        Assert.Empty(sender.Sent);
    }
}
