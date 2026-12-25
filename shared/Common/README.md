# RealEstate.Common

Shared setup for the API project of every service: the token check, `GET /health`, errors as ProblemDetails, the API page, and the RabbitMQ connection for events. Two lines in `Program.cs` instead of copying about 80 lines from Identity.

## Use it

1. Reference it from the **API** project only (not from Core or Infrastructure):

   ```bash
   dotnet add services/Sales/API reference shared/Common/RealEstate.Common.csproj
   ```

2. `Program.cs`:

   ```csharp
   using RealEstate.Common.Hosting;

   var builder = WebApplication.CreateBuilder(args);

   builder.Services.AddRealEstateServiceDefaults(builder.Configuration); // token check, health, ProblemDetails, OpenAPI
   builder.Services.AddPostgreSqlServices(builder.Configuration);        // your own registrations
   builder.Services.AddScoped<AuctionService>();
   builder.Services.AddControllers();

   var app = builder.Build();

   app.UseRealEstateServiceDefaults("Sales API"); // right after Build(), before MapControllers()
   app.MapControllers();

   app.Run();
   ```

3. Set the signing key (the same value as Identity's `Jwt:Key`, at least 32 characters) in `API/appsettings.Development.json` for local work, or as the environment variable `Jwt__Key` in Docker. Never commit a real key.

   ```json
   { "Jwt": { "Key": "<same value as in services/Identity/API/appsettings.Development.json>" } }
   ```

4. Protect the actions:

   ```csharp
   using RealEstate.Common.Authentication;

   [ApiController]
   [Authorize]                                       // any signed-in user
   public sealed class AuctionController(AuctionService auctionService) : ControllerBase
   {
       [HttpPost("auctions")]
       [Authorize(Roles = RealEstateRoles.Broker)]   // brokers only
       public async Task<IActionResult> OpenAuction(AuctionOpenRequest request, CancellationToken cancellationToken)
       {
           var brokerId = User.GetUserId();          // Guid? from the "sub" claim
           ...
       }
   }
   ```

## What the two calls do

| Call | Adds |
|---|---|
| `AddRealEstateServiceDefaults(configuration)` | `AddProblemDetails()`, `AddHealthChecks()`, `AddRealEstateJwt(configuration)`, `AddRealEstateOpenApi()` |
| `UseRealEstateServiceDefaults(title)` | `UseExceptionHandler()` (500 as ProblemDetails, no exception text), `UseStatusCodePages()` (empty 401/403/404 as ProblemDetails), in Development `/openapi/v1.json` and the Scalar page at `/api` with an Authorize field, `UseAuthentication()`, `UseAuthorization()`, `GET /health` (no token; the gateway calls it every 10 s) |

Each part can also be used alone, e.g. only `builder.Services.AddRealEstateJwt(builder.Configuration)`.

## Token rules (the same as Identity)

| Setting (`Jwt` section) | Default | Rule |
|---|---|---|
| `Issuer` | `identity-service` | must match the token |
| `Audience` | `realestate` | must match the token |
| `Key` | none | required, at least 32 characters; without it the service does not start |
| `ClockSkew` | `00:00:30` | allowed clock difference, at most 5 minutes |

- The signature (HMAC-SHA256) and the lifetime are always checked. A missing, expired or wrong token gives 401; a valid token with the wrong role gives 403.
- Claims keep their short names (`MapInboundClaims = false`): `sub` = user id, `email`, `name`, `role` (`Buyer`, `Seller`, `Broker`). Names are in `RealEstateClaims`, roles in `RealEstateRoles`.
- `User.GetUserId()`, `User.GetEmail()`, `User.GetRole()` read them in a controller.

## Messaging (RabbitMQ)

Services send each other events (`shared/Contracts`) over RabbitMQ with MassTransit 8 (a .NET messaging library; version 8 is free, Apache 2.0; version 9 is paid, so stay on 8.x).

```csharp
using RealEstate.Common.Messaging;

// Only publishes events:
builder.Services.AddRealEstateBus(builder.Configuration, "sales");

// Also listens to events (the consumer class lives in the API project):
builder.Services.AddRealEstateBus(builder.Configuration, "review", bus => bus.AddConsumer<SaleCompletedConsumer>());
```

- `IEventPublisher` (from `shared/Contracts`) is registered for the service classes in `API/Services/`; see `shared/Contracts/README.md`.
- A consumer is a class with `IConsumer<SaleCompleted>` and `Consume(ConsumeContext<SaleCompleted> context)`. It goes in `API/Consumers/`. Keep it thin: call a service and return.
- Each consumer gets its own queue `{service}-{consumer}` in kebab case, e.g. `review-sale-completed`, so every service gets its own copy of each event.
- If a consumer throws, the message is tried again after 1, 5 and 15 seconds, then moved to the queue `<name>_error` (see it at http://localhost:15672).
- If RabbitMQ is down, the service still starts and reconnects by itself; `/health` says `Degraded` (still 200).

Settings (`RabbitMq` section, checked at startup):

| Key | Default | Meaning |
|---|---|---|
| `Host` | `localhost` | Dev Container: `host.docker.internal`; Docker Compose: `rabbitmq`. |
| `Port` | `5672` | AMQP port. |
| `VirtualHost` | `/` | |
| `Username`, `Password` | none, required | Local Compose default `realestate` / `realestate` (`RABBITMQ_USER` / `RABBITMQ_PASSWORD` in `docker/.env`). Put them in `API/appsettings.Development.json`; never commit a real password. |

In API tests, add `services.AddMassTransitTestHarness()` in `ConfigureServices` of the `WebApplicationFactory`: it swaps RabbitMQ for an in-memory bus (see `services/Notification/Tests/EventEmailConsumerTests.cs`).

## Docker

The service image needs this folder too. In `services/<Name>/Dockerfile.dockerignore` add `!shared/Common/` and `!shared/Contracts/`, and in the Dockerfile copy both `.csproj` files before `dotnet restore` and both folders before `dotnet publish`, the same way as the service's own projects (example: `services/Notification/Dockerfile`).

## Tests

`shared/Common.Tests` starts a tiny service in memory with this setup and checks: `/health` without a token, a valid token and its claims, 401 for a missing, wrong-key, wrong-issuer, wrong-audience or expired token, 403 for the wrong role, 500 without exception text, startup failure without `Jwt:Key`, the API description in Development only, and for messaging: a published event reaches a consumer, the queue name, and startup failure without the RabbitMQ host, user or password.

```bash
dotnet test shared/Common.Tests
```
