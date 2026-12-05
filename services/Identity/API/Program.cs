using Identity.Api;
using Identity.Api.Services.Users;
using Identity.Core.Entities.Users;
using Identity.Infrastructure.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddScoped<UserAccountService>();
builder.Services.AddSingleton<UserAccessTokenService>();
builder.Services.AddSingleton<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services
    .AddOptions<UserAccessTokenOptions>()
    .Bind(builder.Configuration.GetSection(UserAccessTokenOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Issuer)
            && !string.IsNullOrWhiteSpace(options.Audience)
            && !string.IsNullOrWhiteSpace(options.SigningKey),
        "Jwt settings 'Issuer', 'Audience' and 'Key' must be set.")
    .ValidateOnStart();

var userAccessTokenOptions = builder.Configuration
    .GetSection(UserAccessTokenOptions.SectionName)
    .Get<UserAccessTokenOptions>()
    ?? new UserAccessTokenOptions();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = userAccessTokenOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = userAccessTokenOptions.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = userAccessTokenOptions.CreateSigningKey(),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = UserAccessTokenService.RoleClaimType,
        };
    });

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.AddComponent<IOpenApiSecurityScheme>(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "JWT from the POST /auth/login response (accessToken field), without the Bearer prefix.",
        });

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, context.Document)] = [],
            });
        }

        return Task.CompletedTask;
    });
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/api", options => options
        .WithTitle("Identity API")
        .AddPreferredSecuritySchemes(JwtBearerDefaults.AuthenticationScheme)
        .EnablePersistentAuthentication());
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
