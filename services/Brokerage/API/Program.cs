using System.Text.Json.Serialization;
using Brokerage.Api.Consumers;
using Brokerage.Api.Errors;
using Brokerage.Api.Services.Brokers;
using Brokerage.App.Services;
using Brokerage.Infrastructure.Data;
using RealEstate.Common.Hosting;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration); // token check, /health, ProblemDetails, OpenAPI
builder.Services.AddExceptionHandler<BrokerageExceptionHandler>();     // domain exceptions → 400 / 404 / 409
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddRealEstateEvents(builder.Configuration);
builder.Services.AddEventConsumers("brokerage", consumers => consumers
    .Add<PropertyOpenedForBrokers, PropertyOpenedForBrokersConsumer>()
    .Add<SaleCompleted, SaleCompletedConsumer>()
    .Add<SaleFailed, SaleFailedConsumer>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IOpenPropertyService, OpenPropertyService>();
builder.Services.AddScoped<IBrokerOfferService, BrokerOfferService>();
builder.Services.AddScoped<ISellerOfferService, SellerOfferService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<BrokerStatsService>();

// Enums as text in JSON, both ways.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseRealEstateServiceDefaults("Brokerage API"); // right after Build(), before MapControllers()
app.MapControllers();

app.Run();

/// <summary>Entry point; public so that tests can start the app in memory.</summary>
public partial class Program;
