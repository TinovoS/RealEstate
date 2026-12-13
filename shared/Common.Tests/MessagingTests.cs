using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RealEstate.Common.Messaging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace RealEstate.Common.Tests;

// The test harness swaps RabbitMQ for an in-memory bus, so no RabbitMQ is needed.
public class MessagingTests
{
    private static readonly Dictionary<string, string?> ValidSettings = new()
    {
        ["RabbitMq:Host"] = "localhost",
        ["RabbitMq:Username"] = "test",
        ["RabbitMq:Password"] = "test",
    };

    [Fact]
    public async Task PublishedEvent_ReachesTheConsumer()
    {
        await using var provider = BuildProvider(ValidSettings, withHarness: true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(
                new SaleFailed { PropertyId = Guid.NewGuid(), BrokerId = Guid.NewGuid() }, CancellationToken.None);
        }

        Assert.True(await harness.Published.Any<SaleFailed>());
        Assert.True(await harness.GetConsumerHarness<SaleFailedConsumer>().Consumed.Any<SaleFailed>());
    }

    [Fact]
    public void QueueName_StartsWithTheServiceName()
    {
        using var provider = BuildProvider(ValidSettings, withHarness: false);

        var formatter = provider.GetRequiredService<IEndpointNameFormatter>();

        Assert.Equal("test-sale-failed", formatter.Consumer<SaleFailedConsumer>());
    }

    [Theory]
    [InlineData("RabbitMq:Username")]
    [InlineData("RabbitMq:Password")]
    [InlineData("RabbitMq:Host")]
    public void MissingSetting_FailsValidation(string missingKey)
    {
        var settings = new Dictionary<string, string?>(ValidSettings) { [missingKey] = "" };
        using var provider = BuildProvider(settings, withHarness: false);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<RabbitMqOptions>>().Value);
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings, bool withHarness)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRealEstateBus(configuration, "test", bus => bus.AddConsumer<SaleFailedConsumer>());
        if (withHarness)
        {
            services.AddMassTransitTestHarness();
        }

        return services.BuildServiceProvider();
    }

    public sealed class SaleFailedConsumer : IConsumer<SaleFailed>
    {
        public Task Consume(ConsumeContext<SaleFailed> context) => Task.CompletedTask;
    }
}
