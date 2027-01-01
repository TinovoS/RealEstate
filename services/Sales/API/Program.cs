using RealEstate.Common.Hosting;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;
using Sales.Api;
using Sales.Api.Consumers;
using Sales.Api.Services;
using Sales.Api.Services.Auctions;
using Sales.Api.Services.Transactions;
using Sales.Infrastructure.PostgreSql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration);
builder.Services.AddRealEstateEvents(builder.Configuration);
builder.Services.AddEventConsumers("sales", consumers => consumers.Add<BrokerContractSigned, BrokerContractSignedConsumer>());
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddScoped<AuctionPropertyService>();
builder.Services.AddScoped<AuctionService>();
builder.Services.AddScoped<AuctionBidService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddHostedService<SalesBackgroundService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddControllers();

builder.Services
    .AddOptions<AuctionOptions>()
    .Bind(builder.Configuration.GetSection(AuctionOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

app.UseRealEstateServiceDefaults("Sales API");
app.MapControllers();

app.Run();
