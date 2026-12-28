# RealEstate.Common

Shared setup for the API project of every service: the token check, `GET /health`, errors as ProblemDetails, the API page, and the queues for events. Two lines in `Program.cs` instead of copying about 80 lines from Identity.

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

## Events

Services send each other events (`shared/Contracts`) over Azure Storage queues. Each service that listens has one queue, `{service}-events`, for example `property-events`.

```csharp
using RealEstate.Common.Messaging;
using RealEstate.Contracts.Events;

builder.Services.AddRealEstateEvents(builder.Configuration);

// Only for a service that listens to events:
builder.Services.AddEventConsumers("property", consumers => consumers.Add<BrokerContractSigned, BrokerContractSignedConsumer>());
```

- `AddRealEstateEvents` registers `IEventPublisher` for the service classes in `API/Services/`. See `shared/Contracts/README.md`.
- A consumer is a class with `IEventConsumer<BrokerContractSigned>` in `API/Consumers/`. It calls a service and returns.
- The service name must be in `EventListeners.cs` for that event. Otherwise the service does not start.
- The service reads its queue every 5 seconds, and at once while the queue has messages. Azure charges for each read, also of an empty queue.
- A message that a service takes is hidden for 1 minute. If the service stops in the middle, the message comes back.
- If a consumer throws, the message is tried again after 1, 5 and 15 seconds. Then it goes to the queue `{service}-events-error`.
- The same event can arrive two times. The second time must change nothing.
- If the queue is down, the service still starts and tries again. `/health` does not check the queue.

| Setting | Default | Meaning |
|---|---|---|
| `StorageQueue:ConnectionString` | none, required | Storage account with the queues. It is a secret in Azure. |

Locally the queues run in Azurite, Microsoft's local copy of Azure Storage: `docker compose up -d azurite` in `docker/`. The connection string contains no secret there:

- Dev Container: `UseDevelopmentStorage=true;DevelopmentStorageProxyUri=http://host.docker.internal`
- Docker Compose: `UseDevelopmentStorage=true;DevelopmentStorageProxyUri=http://azurite`

To see the messages, open Azurite in Azure Storage Explorer.

In API tests, set `StorageQueue:ConnectionString` to a closed port and call the consumer directly. An example is `services/Notification/Tests/EventEmailConsumerTests.cs`.

## Docker

The service image needs this folder too. In `services/<Name>/Dockerfile.dockerignore` add `!shared/Common/` and `!shared/Contracts/`, and in the Dockerfile copy both `.csproj` files before `dotnet restore` and both folders before `dotnet publish`, the same way as the service's own projects (example: `services/Notification/Dockerfile`).

## Tests

`shared/Common.Tests` starts a tiny service in memory with this setup and checks: `/health` without a token, a valid token and its claims, 401 for a missing, wrong-key, wrong-issuer, wrong-audience or expired token, 403 for the wrong role, 500 without exception text, startup failure without `Jwt:Key`, the API description in Development only, and for events: each listener gets a copy, the consumer gets the event unchanged, the retries, the error queue, and startup failure without the connection string.

```bash
dotnet test shared/Common.Tests
```
