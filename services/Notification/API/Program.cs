using Notification.App.Services;
using Notification.Infrastructure.Email;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSmtpEmailServices(builder.Configuration);
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

/// <summary>Entry point; public so that tests can start the app in memory.</summary>
public partial class Program;
