using RealEstate.Common.Hosting;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;
using Sales.Api.Consumers;
using Sales.Api.Services.Auctions;
using Sales.Infrastructure.PostgreSql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration);
builder.Services.AddRealEstateEvents(builder.Configuration);
builder.Services.AddEventConsumers("sales", consumers => consumers.Add<BrokerContractSigned, BrokerContractSignedConsumer>());
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddScoped<AuctionPropertyService>();

var app = builder.Build();

app.UseRealEstateServiceDefaults("Sales API");

app.Run();
