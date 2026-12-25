using Microsoft.Extensions.Options;
using Notification.Api.Consumers;
using Notification.Api.Options;
using Notification.Api.Security;
using Notification.App.Services;
using Notification.App.Templates;
using Notification.Infrastructure.Email;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSmtpEmailServices(builder.Configuration);
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEventEmailService, EventEmailService>();

// Links in the emails point to the frontend; checked at startup.
builder.Services
    .AddOptions<FrontendOptions>()
    .Bind(builder.Configuration.GetSection(FrontendOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton(sp => new FrontendLinks(sp.GetRequiredService<IOptions<FrontendOptions>>().Value.BaseUri));
builder.Services.AddSingleton<EventEmailTemplates>();

builder.Services.AddRealEstateEvents(builder.Configuration);
builder.Services.AddEventConsumers("notification", consumers => consumers
    .Add<ContactExchanged, EventEmailConsumer>()
    .Add<BrokerContractSigned, EventEmailConsumer>()
    .Add<AuctionClosed, EventEmailConsumer>()
    .Add<SaleFollowUpDue, EventEmailConsumer>()
    .Add<EmailVerificationRequested, EventEmailConsumer>());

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
