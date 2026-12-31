using System.Text.Json.Serialization;
using Property.Api.Consumers;
using Property.Api.Errors;
using Property.Api.Services.Properties;
using Property.App.Services;
using Property.Infrastructure.Data;
using Property.Infrastructure.Microsoft.Azure.BlobStorage;
using RealEstate.Common.Hosting;
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration);
builder.Services.AddExceptionHandler<PropertyExceptionHandler>();
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddBlobStorageServices();

builder.Services.AddRealEstateEvents(builder.Configuration);
builder.Services.AddEventConsumers("property", consumers => consumers
    .Add<BrokerContractSigned, BrokerContractSignedConsumer>()
    .Add<AuctionOpened, AuctionOpenedConsumer>()
    .Add<SaleCompleted, SaleCompletedConsumer>()
    .Add<SaleFailed, SaleFailedConsumer>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ISellerPropertyService, SellerPropertyService>();
builder.Services.AddScoped<IPropertyImageService, PropertyImageService>();
builder.Services.AddScoped<IPropertyQueryService, PropertyQueryService>();
builder.Services.AddScoped<PropertyBrokerService>();
builder.Services.AddScoped<PropertyCadastreService>();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseRealEstateServiceDefaults("Property API");
app.MapControllers();

app.Run();

/// <summary>Entry point; public so that tests can start the app in memory.</summary>
public partial class Program;
