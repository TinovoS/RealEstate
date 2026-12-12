var builder = WebApplication.CreateBuilder(args);

// CORS: allowed origins come from config; no credentials, because the token travels in the Authorization header.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader()));

// Routes and clusters live only in the "ReverseProxy" config section.
// Every route strips "/api" through a config transform, because the services have no "/api" prefix.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddHealthChecks();

var app = builder.Build();

// CORS runs before the proxy, so the gateway answers preflight requests itself and services never see them.
app.UseCors();

// Health of the gateway itself only; downstream services are not checked.
app.MapHealthChecks("/health");

app.MapReverseProxy();

app.Run();
