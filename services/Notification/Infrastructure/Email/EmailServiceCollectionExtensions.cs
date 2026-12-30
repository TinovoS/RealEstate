using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notification.Core.Interfaces;

namespace Notification.Infrastructure.Email;

/// <summary>Email registration.</summary>
public static class EmailServiceCollectionExtensions
{
    /// <summary>Registers the SMTP sender and its settings. Wrong settings stop the service at startup.</summary>
    public static IServiceCollection AddSmtpEmailServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddTransient<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
