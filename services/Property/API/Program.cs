using Property.Infrastructure.Data;
using RealEstate.Common.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration); // token check, /health, ProblemDetails, OpenAPI
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddControllers();

var app = builder.Build();

app.UseRealEstateServiceDefaults("Property API"); // right after Build(), before MapControllers()
app.MapControllers();

app.Run();

/// <summary>Entry point; public so that tests can start the app in memory.</summary>
public partial class Program;
