using System.Net.Http.Headers;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Brokerage.Core.Interfaces;
using Brokerage.Infrastructure.Data;
using RealEstate.Contracts;

namespace Brokerage.Tests;

/// <summary>
/// The whole service in memory. No database or RabbitMQ runs in the tests: the repositories are fakes
/// (<see cref="OpenProperties"/>, <see cref="Offers"/>, <see cref="Contracts"/>) and so is the event publisher (<see cref="Events"/>), the bus is MassTransit's in-memory test harness, the connection string points to a closed port, and by default the database health check is left out.
/// </summary>
public sealed class BrokerageApiFactory(bool checkDatabase = false) : WebApplicationFactory<Program>
{
    /// <summary>A port nothing listens on, so a connection fails at once.</summary>
    public const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=main_db;Username=app;Password=app;Timeout=2";

    /// <summary>Signing key for the tests (at least 32 characters).</summary>
    public const string JwtKey = "test-signing-key-for-brokerage-tests-0123456789";

    /// <summary>Clock of the service in the tests.</summary>
    internal FixedTimeProvider Clock { get; } = new(BrokerageTestData.Now);

    internal FakeOpenPropertyRepository OpenProperties { get; } = new();

    internal FakeBrokerOfferRepository Offers { get; } = new();

    internal FakeContractRepository Contracts { get; } = new();

    internal FakeEventPublisher Events { get; } = new();

    /// <summary>A client that sends a token for this user and role.</summary>
    public HttpClient CreateClientAs(Guid userId, string role)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Create(userId, role));
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{PostgreSqlServiceCollectionExtensions.ConnectionStringName}", UnreachableDatabase);
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.UseSetting("RabbitMq:Username", "test");
        builder.UseSetting("RabbitMq:Password", "test");

        builder.ConfigureServices(services =>
        {
            services.AddMassTransitTestHarness();
            services.Replace(ServiceDescriptor.Singleton<IOpenPropertyRepository>(OpenProperties));
            services.Replace(ServiceDescriptor.Singleton<IBrokerOfferRepository>(Offers));
            services.Replace(ServiceDescriptor.Singleton<IContractRepository>(Contracts));
            services.Replace(ServiceDescriptor.Singleton<IEventPublisher>(Events));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));

            if (!checkDatabase)
            {
                services.Configure<HealthCheckServiceOptions>(options =>
                {
                    var database = options.Registrations.Where(check => check.Name == nameof(BrokerageDbContext)).ToList();
                    database.ForEach(check => options.Registrations.Remove(check));
                });
            }
        });
    }
}
