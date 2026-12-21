using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Property.Infrastructure.Data;

namespace Property.Tests;

/// <summary>
/// The whole service in memory. No database runs in the tests: the connection string points to a closed port,
/// and by default the database health check is left out so <c>/health</c> shows the service itself.
/// </summary>
public sealed class PropertyApiFactory(bool checkDatabase = false) : WebApplicationFactory<Program>
{
    /// <summary>A port nothing listens on, so a connection fails at once.</summary>
    public const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=main_db;Username=app;Password=app;Timeout=2";

    /// <summary>Signing key for the tests (at least 32 characters).</summary>
    public const string JwtKey = "test-signing-key-for-property-tests-0123456789";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{PostgreSqlServiceCollectionExtensions.ConnectionStringName}", UnreachableDatabase);
        builder.UseSetting("Jwt:Key", JwtKey);

        if (!checkDatabase)
        {
            builder.ConfigureServices(services => services.Configure<HealthCheckServiceOptions>(options =>
            {
                var database = options.Registrations.Where(check => check.Name == nameof(PropertyDbContext)).ToList();
                database.ForEach(check => options.Registrations.Remove(check));
            }));
        }
    }
}
