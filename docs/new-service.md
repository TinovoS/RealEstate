# How to add a new service

This guide shows how to build a service with the team's layout and code rules. The examples use `Sales`. Replace it with your service name.

`services/Identity/` is the reference for the layout. Property, Brokerage and Notification have an older layout with an `App` project. Do not copy their structure.

| Service | Folder | Port | Gateway paths (already configured) | Database |
|---|---|---|---|---|
| Property | `services/Property/` | 5002 | `/properties/**` | `main_db`, tables `property_*` |
| Brokerage | `services/Brokerage/` | 5003 | `/broker-offers/**`, `/contracts/**`, `/brokerage/**` | `main_db`, tables `brokerage_*` |
| Sales | `services/Sales/` | 5004 | `/bids/**`, `/transactions/**`, `/auctions/**` | `main_db`, tables `sales_*` |
| Review | `services/Review/` | 5006 | `/reviews/**` | `main_db`, tables `review_*` |

Run the `dotnet` commands in the Dev Container, from the repository root.

## 1. Create the projects

A service has three projects. Dependencies point to Core.

| Folder | Project | Contents | References |
|---|---|---|---|
| `Core/` | `Sales.Core` | Entities with their rules, repository interfaces, enums, exceptions. **No NuGet packages.** | nothing |
| `Infrastructure/` | `Sales.Infrastructure` | Code that talks to an external service, for example PostgreSQL. | Core |
| `API/` | `Sales.Api` | Controllers, services with the business logic, requests and responses, `Program.cs`. | Core, Infrastructure, `shared/Common` |

```bash
S=Sales
dotnet new classlib -n $S.Core           -o services/$S/Core
dotnet new classlib -n $S.Infrastructure -o services/$S/Infrastructure
dotnet new web      -n $S.Api            -o services/$S/API

dotnet add services/$S/Infrastructure reference services/$S/Core
dotnet add services/$S/API            reference services/$S/Core services/$S/Infrastructure shared/Common

dotnet add services/$S/Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.4
dotnet add services/$S/Infrastructure package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore --version 10.0.16
dotnet add services/$S/API            package Microsoft.EntityFrameworkCore.Design --version 10.0.16

dotnet sln RealEstate.slnx add --solution-folder services/$S \
  services/$S/Core services/$S/Infrastructure services/$S/API
```

Then clean up the template files:

- Delete the two `Class1.cs` files.
- Remove `<TargetFramework>`, `<Nullable>` and `<ImplicitUsings>` from each `.csproj`. `Directory.Build.props` sets them for all projects.
- In `API/Properties/launchSettings.json`, keep only the `http` profile. Set `applicationUrl` to the port in the table, for example `http://localhost:5004`.

Every `Microsoft.*` package must be 10.0.x. Without `--version`, `dotnet add package` can select a version that does not work with .NET 10.

## 2. Where each type goes

| Type | Place |
|---|---|
| Entity and its repository interface | `Core/Entities/<Module>/<Entity>/` |
| Enum | `Core/Enums/<Module>/` |
| `IRepository<T>` | `Core/` |
| Exception | `Core/Exceptions/` |
| `DbContext` and `AddPostgreSqlServices` | `Infrastructure/PostgreSql/` |
| Base class `Repository<T>` | `Infrastructure/PostgreSql/Repositories/` |
| Repository | `Infrastructure/PostgreSql/Repositories/<Module>/` |
| Migration | `Infrastructure/PostgreSql/Migrations/` |
| Client of another external service | `Infrastructure/<Vendor>/<Service>/` |
| Controller | `API/Controllers/` |
| Service with business logic | `API/Services/<Module>/` |
| Request and response | `API/Models/<Module>/` |
| Event consumer | `API/Consumers/` |
| Helper | `API/Utilities/<Module>/` |

A module is a business area, for example `Auctions`. The `<Entity>` folder is not part of the namespace.

These rules keep the layers separate:

- A controller calls a service. It does not use a repository or the `DbContext`.
- A controller returns a response class, never an entity.
- The API project uses Infrastructure types only in `Program.cs`.
- Core does not mention a vendor, a database or an HTTP status, also not in comments.
- Database queries are in repositories, not in Core.
- Code that does not talk to an external service does not go in Infrastructure.

## 3. Program.cs

`shared/Common` adds the token check, `GET /health`, ProblemDetails errors and the API page.

```csharp
using RealEstate.Common.Hosting;
using RealEstate.Common.Messaging;
using Sales.Api.Services.Auctions;
using Sales.Infrastructure.PostgreSql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealEstateServiceDefaults(builder.Configuration);
builder.Services.AddRealEstateEvents(builder.Configuration);
builder.Services.AddPostgreSqlServices(builder.Configuration);
builder.Services.AddScoped<AuctionService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddControllers();

var app = builder.Build();

app.UseRealEstateServiceDefaults("Sales API");
app.MapControllers();

app.Run();
```

- **`GET /health` is mandatory.** `UseRealEstateServiceDefaults` maps it. Without it, the gateway answers `503` for all routes of the service after about 20 seconds.
- **Routes have no `/api` prefix.** The gateway forwards the path unchanged. In Development, `/api` shows the Scalar page of the service.

Put the local settings in `API/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "MainDb": "Host=host.docker.internal;Port=5432;Database=main_db;Username=app;Password=app"
  },
  "Jwt": {
    "Key": "<the value from services/Identity/API/appsettings.Development.json>"
  },
  "StorageQueue": {
    "ConnectionString": "UseDevelopmentStorage=true;DevelopmentStorageProxyUri=http://host.docker.internal"
  }
}
```

Never commit a real key or password. In Docker, they come from environment variables, for example `Jwt__Key`.

## 4. Entity, service and controller

An entity has a constructor and private setters. It changes only through its methods, and the methods check the rules.

```csharp
namespace Sales.Core.Entities.Auctions;

/// <summary>Auction for one property. It changes only through its methods.</summary>
public sealed class Auction
{
    /// <summary>Creates an auction that is open until its end time.</summary>
    public Auction(Guid id, Guid propertyId, Guid brokerId, DateTimeOffset endsAt)
    {
        Id = id;
        PropertyId = propertyId;
        BrokerId = brokerId;
        EndsAt = endsAt;
    }

    /// <summary>Auction id.</summary>
    public Guid Id { get; private set; }

    /// <summary>Property for sale.</summary>
    public Guid PropertyId { get; private set; }

    /// <summary>Broker who opened the auction.</summary>
    public Guid BrokerId { get; private set; }

    /// <summary>End time (UTC).</summary>
    public DateTimeOffset EndsAt { get; private set; }

    /// <summary>Returns true until the end time.</summary>
    public bool IsOpen(DateTimeOffset now)
    {
        return now < EndsAt;
    }
}
```

A service is one `sealed` class without an interface. It uses repository interfaces, throws Core exceptions and logs with `[LoggerMessage]` methods.

```csharp
using Sales.Core.Entities.Auctions;
using Sales.Core.Exceptions;

namespace Sales.Api.Services.Auctions;

/// <summary>Auction rules.</summary>
public sealed partial class AuctionService(IAuctionRepository auctionRepository, ILogger<AuctionService> logger)
{
    /// <summary>Opens an auction.</summary>
    public async Task<Auction> OpenAsync(
        Guid propertyId,
        Guid brokerId,
        DateTimeOffset endsAt,
        CancellationToken cancellationToken = default)
    {
        var auction = new Auction(Guid.CreateVersion7(), propertyId, brokerId, endsAt);
        await auctionRepository.AddAsync(auction, cancellationToken);

        LogAuctionOpened(logger, auction.Id, propertyId);

        return auction;
    }

    /// <summary>Gets an auction by id.</summary>
    public async Task<Auction> GetAuctionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await auctionRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Auction does not exist.");
    }

    [LoggerMessage(LogLevel.Information, "Auction {AuctionId} opened for property {PropertyId}")]
    private static partial void LogAuctionOpened(ILogger logger, Guid auctionId, Guid propertyId);
}
```

A controller handles one route segment. Each action has its full route, and the controller has no `[Route]` attribute.

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sales.Api.Models.Auctions;
using Sales.Api.Services.Auctions;
using Sales.Core.Exceptions;

namespace Sales.Api.Controllers;

/// <summary>Auctions.</summary>
[ApiController]
[Authorize]
public sealed class AuctionController(AuctionService auctionService) : ControllerBase
{
    /// <summary>Returns an auction.</summary>
    [HttpGet("auctions/{id:guid}")]
    [ProducesResponseType<AuctionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuction(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var auction = await auctionService.GetAuctionAsync(id, cancellationToken);
            return Ok(AuctionResponse.FromAuction(auction));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }
}
```

The action catches the Core exceptions that it can get:

| Exception | Answer |
|---|---|
| `BusinessRuleViolationException` | 400, `ValidationProblem(ModelState)` |
| `NotFoundException` | 404, `Problem(...)` |
| `ConflictException` | 409, `Problem(...)` |

Copy these three exceptions from `services/Identity/Core/Exceptions/`. Do not add an exception class for each entity.

## 5. The user

Identity issues the token. `shared/Common` checks it with the same rules.

- Protect an action with `[Authorize]` or `[Authorize(Roles = RealEstateRoles.Broker)]`.
- Read the user with `User.GetUserId()`, `User.GetEmail()` and `User.GetRole()`.
- Identify a user by the id from the token, never by email. An email can change.
- Never take the id of the signed-in user from the request body.

A missing or wrong token gives 401. The wrong role gives 403. All settings are in `shared/Common/README.md`.

## 6. Database

- Use `main_db`. Start each table name with the service name, for example `sales_auctions`.
- A service reads and writes only its own tables. There are no foreign keys or joins between services.
- Copy `IRepository<T>` and `Repository<T>` from Identity. Use `Guid` for the id.
- `Repository<T>` saves and turns database conflicts into `ConflictException`. Do not repeat this code in a repository.
- A repository sets its two conflict messages and implements only its own methods. Each method has a clear name and returns its entity.
- Store an enum as text with `HasConversion<string>()`.
- Add `Property<uint>("Version").IsRowVersion()` to each entity that can change. Two changes at the same time then give 409.
- Use `ValueGeneratedNever()` for an id that the code creates.

The services share `main_db`, so each service needs its own migration history table. Set it in `AddPostgreSqlServices`:

```csharp
services.AddDbContext<SalesDbContext>(options => options.UseNpgsql(
    connectionString,
    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Sales")));
services.AddScoped<IAuctionRepository, AuctionRepository>();

services.AddHealthChecks().AddDbContextCheck<SalesDbContext>();
```

Start the database with `docker compose up -d postgres` in `docker/`, on the host. Then create and apply a migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project services/$S/Infrastructure --startup-project services/$S/API --output-dir PostgreSql/Migrations
dotnet ef database update --project services/$S/Infrastructure --startup-project services/$S/API
```

Do not change a migration that is merged into `develop`. Add a new one.

## 7. Events between services

A service does not call another service over HTTP. It publishes an event to an Azure Storage queue. `shared/Contracts/README.md` lists the events, their publishers and their listeners.

**Publish.** Use `IEventPublisher` in the service class. Save the change first, then publish. There is no outbox, so log a failed publish and keep the change.

**Listen.** Add your service name to `shared/Contracts/EventListeners.cs`. Then add a consumer in `API/Consumers/` that only calls a service. Register it in `Program.cs`:

```csharp
builder.Services.AddEventConsumers("sales", consumers => consumers.Add<BrokerContractSigned, BrokerContractSignedConsumer>());
```

- An event can arrive two times. The second time must change nothing.
- If you need data from another service, keep a copy from its event in your own table.
- Notification sends the emails. Put the addresses in the event, and write no email code.
- The event classes are a team agreement. Change them only when the team agrees.
- When you add a listener, update the table in `shared/Contracts/README.md`.

Start the local queues with `docker compose up -d azurite` in `docker/`. Queue names and retries are in `shared/Common/README.md`.

## 8. Code rules

**Simplicity**

- Write the least code in the fewest files. Build nothing for later.
- An interface with one implementation is not necessary, except the repository interface of an entity.
- Extend an existing endpoint, service or entity before you add a new one.
- Give a reason in the pull request for each new NuGet package.

**Types and names**

- One class per file. Classes are `sealed`.
- Requests, responses and other models are classes, not records.
- A mandatory property is `required`. It is not a `[Required]` attribute.
- Start each type name with its business area in full words, for example `AuctionOpenRequest`.
- An options class has a `SectionName` constant and its own defaults. Do not repeat the defaults in `appsettings.json`.
- A secret is `string?` and has no default. The service checks it at startup.

**API**

- Bind a simple type directly. Do not make a request class with one property.
- Make separate endpoints. Do not use a flag that changes what an endpoint does.
- Calculate a status when you can. Do not store a value that you can calculate.

**Text**

- Everything is in English: code, comments, messages, commits and documentation.
- Each public member has a one-line `<summary>`.
- Write an inline comment only for a reason that the code does not show. Do not write ticket numbers in code.
- Never log an email, a password or a token.

## 9. Tests

Do not add a .NET test project to a new service yet. First, the team agrees on a test strategy that starts from the specification, with MSTest.

The existing test projects stay. CI runs them on each pull request, and they must pass.

## 10. Run with the gateway

1. Start the service with `dotnet run` in `services/$S/API`.
2. Start the gateway with `dotnet run` in `gateway/API`, or with `docker compose up -d gateway` in `docker/`.
3. Call the service through the gateway, for example `http://localhost:5000/auctions/<id>`.

A `502` or `503` answer means that the gateway cannot reach the service or its `/health`.

A path that is not in the first table needs a new route in `gateway/API/appsettings.json`. It also needs a line in `gateway/Tests/ProxyConfigTests.cs`. Ask Nikola, who owns the gateway.

## 11. Docker

Do these steps when the service is ready for Docker Compose:

1. Copy `Dockerfile` and `Dockerfile.dockerignore` from `services/Identity/` and replace the service name.
2. Add `shared/Common` and `shared/Contracts` to both files. `services/Notification/` shows how.
3. Add the service `sales-api` with the container name `re-sales` to `docker/docker-compose.yaml`.
4. Set `ConnectionStrings__MainDb`, `Jwt__Key` and `StorageQueue__ConnectionString` there.
5. Set `SALES_URL=http://sales-api:8080/` in `docker/.env`, so that the gateway uses the container.

## Checklist before the pull request

- [ ] The service has three projects, and all are in `RealEstate.slnx`
- [ ] Core has no packages and no project references
- [ ] Each type is in the place from section 2
- [ ] Services have no interface, and controllers have no `[Route]` attribute
- [ ] `GET /health` answers `200`
- [ ] The port matches the table, and routes have no `/api` prefix
- [ ] Errors are ProblemDetails
- [ ] Table names start with the service name, and the migration history table has the service name
- [ ] Events are published after the change is saved
- [ ] No real key or password is in Git
- [ ] `dotnet build RealEstate.slnx` and `dotnet test RealEstate.slnx` pass
- [ ] The service answers through the gateway
- [ ] `services/$S/README.md` describes the endpoints and settings, and `CLAUDE.md` describes the structure
- [ ] The branch starts from `develop`, and the pull request goes to `develop`
