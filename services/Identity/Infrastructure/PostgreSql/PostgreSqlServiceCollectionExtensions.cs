using Azure.Core;
using Azure.Identity;
using Identity.Core.Entities.Users;
using Identity.Infrastructure.PostgreSql.Repositories.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Identity.Infrastructure.PostgreSql;

/// <summary>PostgreSQL registration.</summary>
public static class PostgreSqlServiceCollectionExtensions
{
    /// <summary>Registers the database settings, the database, the repositories and the health check.</summary>
    public static IServiceCollection AddPostgreSqlServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<PostgreSqlOptions>()
            .Bind(configuration.GetSection(PostgreSqlOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.AuthDb), "Connection string 'AuthDb' is missing or empty.")
            .ValidateOnStart();

        services.AddDbContext<AuthenticationDbContext>((serviceProvider, options) => options.UseNpgsql(
            serviceProvider.GetRequiredService<IOptions<PostgreSqlOptions>>().Value.AuthDb,
            npgsql => npgsql.ConfigureDataSource(dataSource =>
            {
                if (string.IsNullOrEmpty(dataSource.ConnectionStringBuilder.Password))
                {
                    UseMicrosoftEntraToken(dataSource);
                }
            })));
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();

        services.AddHealthChecks().AddDbContextCheck<AuthenticationDbContext>();

        return services;
    }

    /// <summary>Logs in with a Microsoft Entra token: from <c>az login</c> locally, from the managed identity in Azure.</summary>
    private static void UseMicrosoftEntraToken(NpgsqlDataSourceBuilder dataSource)
    {
        var credential = new DefaultAzureCredential();
        var tokenRequest = new TokenRequestContext(["https://ossrdbms-aad.database.windows.net/.default"]);

        // The Azure CLI can return a cached token with only a few minutes left, so refresh often.
        dataSource.UsePeriodicPasswordProvider(
            async (_, cancellationToken) => (await credential.GetTokenAsync(tokenRequest, cancellationToken)).Token,
            TimeSpan.FromMinutes(5),
            TimeSpan.FromSeconds(10));
    }
}
