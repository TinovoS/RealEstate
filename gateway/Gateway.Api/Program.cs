using Gateway.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGatewayCors();
builder.Services.AddGatewayProxy(builder.Configuration);
builder.Services.AddGatewayProblemDetails();
builder.Services.AddGatewayRateLimiting();
builder.Services.AddGatewayHealthChecks();

var app = builder.Build();

app.UseGatewayPipeline();
app.MapGatewayEndpoints();

app.Run();
