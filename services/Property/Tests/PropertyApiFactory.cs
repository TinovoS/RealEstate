using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Property.Core.Interfaces;
using Property.Infrastructure.Data;
using RealEstate.Contracts;

namespace Property.Tests;

/// <summary>The whole service in memory, with fakes for the database and the queue.</summary>
public sealed class PropertyApiFactory(bool checkDatabase = false) : WebApplicationFactory<Program>
{
    /// <summary>A port nothing listens on, so a connection fails at once.</summary>
    public const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=main_db;Username=app;Password=app;Timeout=2";

    /// <summary>Queues on a port nothing listens on, so the tests never read real queues.</summary>
    public const string UnreachableStorage = "DefaultEndpointsProtocol=http;AccountName=test;AccountKey=dGVzdA==;QueueEndpoint=http://127.0.0.1:1/test";

    /// <summary>Signing key for the tests (at least 32 characters).</summary>
    public const string JwtKey = "test-signing-key-for-property-tests-0123456789";

    /// <summary>Clock of the service in the tests.</summary>
    internal FixedTimeProvider Clock { get; } = new(PropertyTestData.Now);

    internal FakePropertyRepository Repository { get; } = new();

    internal FakeEventPublisher Events { get; } = new();

    internal FakeImageStorage Images { get; } = new();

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
        builder.UseSetting("BlobStorage:ConnectionString", UnreachableStorage);

        builder.ConfigureServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IPropertyRepository>(Repository));
            services.Replace(ServiceDescriptor.Singleton<IEventPublisher>(Events));
            services.Replace(ServiceDescriptor.Singleton<IImageStorage>(Images));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));

            if (!checkDatabase)
            {
                services.Configure<HealthCheckServiceOptions>(options =>
                {
                    var database = options.Registrations.Where(check => check.Name == nameof(PropertyDbContext)).ToList();
                    database.ForEach(check => options.Registrations.Remove(check));
                });
            }
        });
    }
}
