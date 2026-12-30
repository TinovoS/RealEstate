using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Brokerage.Core.Interfaces;
using Brokerage.Infrastructure.Data;
using RealEstate.Contracts;

namespace Brokerage.Tests;

/// <summary>The whole service in memory, with fakes for the database and the queue.</summary>
public sealed class BrokerageApiFactory(bool checkDatabase = false) : WebApplicationFactory<Program>
{
    /// <summary>A port nothing listens on, so a connection fails at once.</summary>
    public const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=main_db;Username=app;Password=app;Timeout=2";

    /// <summary>Queues on a port nothing listens on, so the tests never read real queues.</summary>
    public const string UnreachableStorage = "DefaultEndpointsProtocol=http;AccountName=test;AccountKey=dGVzdA==;QueueEndpoint=http://127.0.0.1:1/test";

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
        builder.UseSetting("StorageQueue:ConnectionString", UnreachableStorage);

        builder.ConfigureServices(services =>
        {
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
