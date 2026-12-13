using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RealEstate.Contracts;

namespace RealEstate.Common.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>Waits before each new try when a consumer throws: 3 more tries, then the message goes to the <c>_error</c> queue.</summary>
    public static readonly TimeSpan[] RetryIntervals = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    /// <summary>
    /// Connects the service to RabbitMQ through MassTransit and registers <see cref="IEventPublisher"/>.
    /// Each consumer gets its own queue named <c>{serviceName}-{consumer}</c> in kebab case,
    /// e.g. <c>notification-event-email</c> for <c>EventEmailConsumer</c>.
    /// When RabbitMQ is down the service still starts and reconnects by itself; <c>/health</c> then says <c>Degraded</c> (still 200).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Reads the <c>RabbitMq</c> section (<see cref="RabbitMqOptions"/>).</param>
    /// <param name="serviceName">Short service name used as the queue prefix, e.g. <c>notification</c>.</param>
    /// <param name="configure">Registers the consumers, e.g. <c>bus =&gt; bus.AddConsumer&lt;EventEmailConsumer&gt;()</c>.</param>
    public static IServiceCollection AddRealEstateBus(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName,
        Action<IBusRegistrationConfigurator>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        services
            .AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        services.AddMassTransit(bus =>
        {
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(serviceName, includeNamespace: false));

            // A broken RabbitMQ connection must not make the gateway drop the service's HTTP routes.
            bus.ConfigureHealthCheckOptions(health => health.MinimalFailureStatus = HealthStatus.Degraded);

            configure?.Invoke(bus);

            bus.UsingRabbitMq((context, rabbit) =>
            {
                var options = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
                rabbit.Host(options.Host, (ushort)options.Port, options.VirtualHost, host =>
                {
                    host.Username(options.Username);
                    host.Password(options.Password);
                });

                rabbit.UseMessageRetry(retry => retry.Intervals(RetryIntervals));
                rabbit.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
