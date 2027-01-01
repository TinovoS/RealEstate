using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.Core.Entities.Auctions;
using Sales.Core.Entities.Transactions;
using Sales.Infrastructure.PostgreSql.Repositories.Auctions;
using Sales.Infrastructure.PostgreSql.Repositories.Transactions;

namespace Sales.Infrastructure.PostgreSql;

/// <summary>PostgreSQL registration.</summary>
public static class PostgreSqlServiceCollectionExtensions
{
    /// <summary>Registers the database, the repositories and the health check.</summary>
    public static IServiceCollection AddPostgreSqlServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MainDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'MainDb' is missing or empty.");
        }

        services.AddDbContext<SalesDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Sales")));
        services.AddScoped<IAuctionPropertyRepository, AuctionPropertyRepository>();
        services.AddScoped<IAuctionRepository, AuctionRepository>();
        services.AddScoped<IAuctionBidRepository, AuctionBidRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();

        services.AddHealthChecks().AddDbContextCheck<SalesDbContext>();

        return services;
    }
}
