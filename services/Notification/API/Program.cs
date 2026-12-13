using Notification.Api.Security;
using Notification.App.Services;
using Notification.Infrastructure.Email;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSmtpEmailServices(builder.Configuration);
builder.Services.AddScoped<INotificationService, NotificationService>();

// The key other services must send in X-Api-Key; checked at startup.
builder.Services
    .AddOptions<ApiKeyOptions>()
    .Bind(builder.Configuration.GetSection(ApiKeyOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<ApiKeyMiddleware>();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

/// <summary>Entry point; public so that tests can start the app in memory.</summary>
public partial class Program;
