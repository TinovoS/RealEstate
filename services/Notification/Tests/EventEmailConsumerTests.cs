using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Notification.Core.Exceptions;
using Notification.Core.Interfaces;
using RealEstate.Common.Messaging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace Notification.Tests;

/// <summary>The consumers of the whole service: an event goes in, emails come out of the fake sender.</summary>
public sealed class EventEmailConsumerTests : IDisposable
{
    private readonly FakeEmailSender sender = new();
    private readonly WebApplicationFactory<Program> factory;

    public EventEmailConsumerTests()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("ApiKey:Key", "test-notification-key-0123456789abcdef")
            .UseSetting("StorageQueue:ConnectionString", FakeEmailSender.UnreachableStorage)
            .ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailSender>(sender))));
    }

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task ContactExchanged_SendsTwoEmails()
    {
        await ConsumeAsync(new ContactExchanged
        {
            PropertyId = Guid.NewGuid(),
            BrokerId = Guid.NewGuid(),
            BrokerEmail = "broker@example.com",
            BuyerId = Guid.NewGuid(),
            BuyerEmail = "buyer@example.com",
        });

        Assert.Equal(["broker@example.com", "buyer@example.com"], sender.Sent.Select(message => message.To).Order());
    }

    [Fact]
    public async Task EmailVerificationRequested_SendsTheCode()
    {
        await ConsumeAsync(new EmailVerificationRequested
        {
            UserId = Guid.NewGuid(),
            Email = "ana@example.com",
            Code = "482913",
        });

        var message = Assert.Single(sender.Sent);
        Assert.Contains("482913", message.Body);
    }

    [Fact]
    public async Task MailServerDown_ConsumerFails()
    {
        sender.FailWith = new EmailDeliveryException("The mail server could not take the message.");

        await Assert.ThrowsAsync<EmailDeliveryException>(() => ConsumeAsync(new AuctionClosed
        {
            AuctionId = Guid.NewGuid(),
            PropertyId = Guid.NewGuid(),
            BrokerEmail = "broker@example.com",
            BidCount = 2,
        }));

        Assert.Empty(sender.Sent);
    }

    [Fact]
    public void EveryEventForThisService_HasAConsumer()
    {
        var events = EventListeners.ByEvent.Where(pair => pair.Value.Contains("notification")).Select(pair => pair.Key);

        using var scope = factory.Services.CreateScope();
        Assert.All(events, type => Assert.NotNull(scope.ServiceProvider.GetService(typeof(IEventConsumer<>).MakeGenericType(type))));
    }

    private async Task ConsumeAsync<TEvent>(TEvent @event)
        where TEvent : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventConsumer<TEvent>>().ConsumeAsync(@event, CancellationToken.None);
    }
}
