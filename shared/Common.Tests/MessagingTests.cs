using Azure.Storage.Queues;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RealEstate.Common.Messaging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace RealEstate.Common.Tests;

public class MessagingTests
{
    private static readonly BrokerContractSigned Signed = new()
    {
        PropertyId = Guid.NewGuid(),
        SellerId = Guid.NewGuid(),
        SellerEmail = "seller@example.com",
        BrokerId = Guid.NewGuid(),
        BrokerEmail = "đorđe@example.com",
        AgreedPrice = 187_500.50m,
    };

    private readonly FakeQueueServiceClient storage = new();
    private readonly SignedConsumer consumer = new();

    [Fact]
    public async Task PublishedEvent_GoesToTheQueueOfEachListener()
    {
        await using var provider = BuildProvider();

        await provider.GetRequiredService<IEventPublisher>().PublishAsync(Signed, CancellationToken.None);

        Assert.Equal(["notification-events", "property-events", "sales-events"], storage.Queues.Keys.Where(name => !name.EndsWith("-error")).Order());
        Assert.All(["notification-events", "property-events", "sales-events"], name => Assert.Single(storage.Queues[name].Messages));
    }

    [Fact]
    public async Task PublishedEvent_ReachesTheConsumerUnchanged_AndLeavesTheQueue()
    {
        await using var provider = BuildProvider();
        await provider.GetRequiredService<IEventPublisher>().PublishAsync(Signed, CancellationToken.None);
        var worker = Worker(provider);

        Assert.True(await worker.HandleNextAsync(CancellationToken.None));
        Assert.False(await worker.HandleNextAsync(CancellationToken.None));

        Assert.Equal(Signed, Assert.Single(consumer.Received));
        Assert.Empty(storage.Queues["property-events"].Messages);
    }

    [Fact]
    public async Task FailingConsumer_IsTriedFourTimes_ThenTheMessageGoesToTheErrorQueue()
    {
        consumer.Fail = true;
        await using var provider = BuildProvider();
        await provider.GetRequiredService<IEventPublisher>().PublishAsync(Signed, CancellationToken.None);
        var message = Assert.Single(storage.Queues["property-events"].Messages);
        var worker = Worker(provider);

        while (await worker.HandleNextAsync(CancellationToken.None))
        {
        }

        Assert.Equal(4, consumer.Received.Count);
        Assert.Equal(EventQueueWorker.RetryDelays, storage.Queues["property-events"].RetryDelays);
        Assert.Empty(storage.Queues["property-events"].Messages);
        Assert.Equal([message], storage.Queues["property-events-error"].Messages);
    }

    [Fact]
    public async Task UnreadableMessage_GoesToTheErrorQueue()
    {
        await using var provider = BuildProvider();
        await storage.GetQueueClient("property-events").SendMessageAsync("not json");
        var worker = Worker(provider);

        while (await worker.HandleNextAsync(CancellationToken.None))
        {
        }

        Assert.Equal(["not json"], storage.Queues["property-events-error"].Messages);
    }

    [Fact]
    public void ServiceThatIsNotAListener_CannotAddAConsumer()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddEventConsumers("identity", consumers => consumers.Add<BrokerContractSigned, SignedConsumer>()));

        Assert.Contains(nameof(EventListeners), error.Message);
    }

    [Fact]
    public void EveryEvent_IsInEventListeners()
    {
        var events = typeof(EventListeners).Assembly.GetTypes().Where(type => type.Namespace == typeof(SaleFailed).Namespace && type.IsPublic);

        Assert.Equal(events.OrderBy(type => type.Name), EventListeners.ByEvent.Keys.OrderBy(type => type.Name));
    }

    [Fact]
    public async Task MissingConnectionString_FailsValidation()
    {
        await using var provider = BuildProvider(connectionString: "");

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StorageQueueOptions>>().Value);
    }

    private static EventQueueWorker Worker(ServiceProvider provider) =>
        provider.GetServices<IHostedService>().OfType<EventQueueWorker>().Single();

    private ServiceProvider BuildProvider(string connectionString = "UseDevelopmentStorage=true")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["StorageQueue:ConnectionString"] = connectionString })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRealEstateEvents(configuration);
        services.AddEventConsumers("property", consumers => consumers.Add<BrokerContractSigned, SignedConsumer>());
        services.Replace(ServiceDescriptor.Singleton<QueueServiceClient>(storage));
        services.Replace(ServiceDescriptor.Singleton<IEventConsumer<BrokerContractSigned>>(consumer));

        return services.BuildServiceProvider();
    }

    private sealed class SignedConsumer : IEventConsumer<BrokerContractSigned>
    {
        public List<BrokerContractSigned> Received { get; } = [];

        public bool Fail { get; set; }

        public Task ConsumeAsync(BrokerContractSigned @event, CancellationToken cancellationToken)
        {
            Received.Add(@event);
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.CompletedTask;
        }
    }
}
