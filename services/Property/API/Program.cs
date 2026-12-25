using System.Text.Json.Serialization;
using Property.Api.Consumers;
using Property.Api.Errors;
using Property.App.Services;
using Property.Infrastructure.Data;
using Property.Infrastructure.Images;
using RealEstate.Common.Hosting;
using RealEstate.Common.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration); // token check, /health, ProblemDetails, OpenAPI
builder.Services.AddExceptionHandler<PropertyExceptionHandler>();      // domain exceptions → 400 / 404 / 409
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddImageStorage(builder.Configuration);             // image files on disk (ImageStorage:RootPath)

// Publishes PropertyOpenedForBrokers and takes BrokerContractSigned (queue property-broker-contract-signed);
// settings in the RabbitMq section.
builder.Services.AddRealEstateBus(builder.Configuration, "property", bus => bus.AddConsumer<BrokerContractSignedConsumer>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ISellerPropertyService, SellerPropertyService>();
builder.Services.AddScoped<IPropertyImageService, PropertyImageService>();
builder.Services.AddScoped<IPropertyQueryService, PropertyQueryService>();
builder.Services.AddScoped<IBrokerPropertyService, BrokerPropertyService>();

// Enums as text in JSON ("type": "Apartment"), both ways.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseRealEstateServiceDefaults("Property API"); // right after Build(), before MapControllers()
app.MapControllers();

app.Run();

/// <summary>Entry point; public so that tests can start the app in memory.</summary>
public partial class Program;
