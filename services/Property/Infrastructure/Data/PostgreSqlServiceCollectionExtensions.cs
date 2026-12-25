using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Property.Core.Interfaces;
using Property.Infrastructure.Data.Repositories;

namespace Property.Infrastructure.Data;

/// <summary>PostgreSQL registration.</summary>
public static class PostgreSqlServiceCollectionExtensions
{
    /// <summary>The connection string name: <c>ConnectionStrings:MainDb</c>.</summary>
    public const string ConnectionStringName = "MainDb";

    /// <summary>Registers the database and the repository, and adds the database to <c>GET /health</c>.</summary>
    public static IServiceCollection AddPostgreSqlServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is missing or empty.");
        }

        services.AddDbContext<PropertyDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(PropertyDbContext.MigrationsHistoryTable)));

        services.AddScoped<IPropertyRepository, PropertyRepository>();

        // Without the database the service cannot do anything, so the gateway should see it as Unhealthy.
        services.AddHealthChecks().AddDbContextCheck<PropertyDbContext>();

        return services;
    }
}
