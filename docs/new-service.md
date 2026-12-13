# How to add a new service

A step-by-step guide for Property, Brokerage, Sales and Review. The examples use `Property`; replace it with your service name. Run the `dotnet` commands in the Dev Container, from the repository root.

| Service | Folder | Port | Gateway paths (already configured) | Database |
|---|---|---|---|---|
| Property | `services/Property/` | 5002 | `/api/properties/**` | `main_db`, tables `property_*` |
| Brokerage | `services/Brokerage/` | 5003 | `/api/broker-offers/**`, `/api/contracts/**`, `/api/brokerage/**` | `main_db`, tables `brokerage_*` |
| Sales | `services/Sales/` | 5004 | `/api/bids/**`, `/api/transactions/**`, `/api/auctions/**` | `main_db`, tables `sales_*` |
| Review | `services/Review/` | 5006 | `/api/reviews/**` | `main_db`, tables `review_*` |

A complete working example with every layer, tests and Docker is `services/Notification/`.

## 1. Create the projects (Clean Architecture)

Four layers plus tests. Dependencies point inward, to Core.

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Property.Core` | `Entities/`, domain rules, repository interfaces, exceptions. **No NuGet packages.** | nothing |
| `App/` | `Property.App` | `Services/` (`IPropertyService` + `PropertyService`), `DTOs/` | Core |
| `Infrastructure/` | `Property.Infrastructure` | `Data/` (`DbContext`), `Repositories/`, `Migrations/`, `Configurations/` | Core |
| `API/` | `Property.Api` | `Controllers/`, `Program.cs` | App, Infrastructure (only to call its registration method) |
| `Tests/` | `Property.Tests` | xUnit tests | API |

```bash
S=Property
dotnet new classlib -n $S.Core           -o services/$S/Core
dotnet new classlib -n $S.App            -o services/$S/App
dotnet new classlib -n $S.Infrastructure -o services/$S/Infrastructure
dotnet new webapi   -n $S.Api            -o services/$S/API --use-controllers
dotnet new xunit    -n $S.Tests          -o services/$S/Tests

dotnet add services/$S/App            reference services/$S/Core
dotnet add services/$S/Infrastructure reference services/$S/Core
dotnet add services/$S/API            reference services/$S/App services/$S/Infrastructure
dotnet add services/$S/Tests          reference services/$S/API

dotnet sln RealEstate.slnx add --solution-folder services/$S \
  services/$S/Core services/$S/App services/$S/Infrastructure services/$S/API services/$S/Tests
```

Then clean up what the templates create:

- Delete `Class1.cs` from the three class libraries, `UnitTest1.cs` from the tests, and the sample `WeatherForecast.cs` and `Controllers/WeatherForecastController.cs` from the API.
- In `API/Properties/launchSettings.json` keep only the `http` profile (see the port below).
- Remove `<TargetFramework>`, `<Nullable>` and `<ImplicitUsings>` from every `.csproj`: `Directory.Build.props` sets them for the whole repository.
- Every `Microsoft.*` package comes from the 10.0.x series with an explicit version, e.g. `dotnet add services/$S/API package Microsoft.AspNetCore.Authentication.JwtBearer --version 10.0.15`.
- Rules that keep the layers clean: controllers call a service from App and never use the `DbContext` or a repository; controllers take and return DTOs, never entities; nothing references API except Tests.

## 2. Program.cs: the minimum every service needs

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPostgreSqlServices(builder.Configuration); // your method in Infrastructure
builder.Services.AddScoped<IPropertyService, PropertyService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();   // mandatory, see below

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();
app.MapHealthChecks("/health");      // mandatory, see below

app.Run();

public partial class Program;          // lets the tests start the app in memory
```

- **`GET /health` is mandatory.** The gateway calls it every 10 s. Without it the service is marked Unhealthy after about 20 s and the gateway answers `503` for all of its routes, even when the service works.
- **No `/api` prefix in the service.** The gateway receives `/api/properties/5` and forwards `/properties/5`, so the controller route is `[Route("properties")]`.
- **Port:** set `applicationUrl` in `API/Properties/launchSettings.json` to `http://localhost:5002` (Brokerage 5003, Sales 5004, Review 5006; 5005 is Notification). The gateway expects exactly these ports.
- **Errors:** return ProblemDetails (`ValidationProblem(...)` for 400, `Problem(...)` for the rest), like Identity and Notification, so the frontend reads every error the same way.

## 3. Checking the user's token

Identity issues the token; every other service only checks it. The token is a JWT signed with HMAC-SHA256.

| Setting | Value |
|---|---|
| Issuer | `identity-service` |
| Audience | `realestate` |
| Signing key | configuration key `Jwt:Key`, the same value as in Identity (locally in `appsettings.Development.json`; never commit a real key) |
| User id | claim `sub` |
| Role | claim `role`: `Buyer`, `Seller` or `Broker` |

Copy the `AddAuthentication().AddJwtBearer(...)` block from `services/Identity/API/Program.cs` (set `MapInboundClaims = false` and `RoleClaimType = "role"`), then add `app.UseAuthentication()` and `app.UseAuthorization()` before `MapControllers()`. Protect actions with `[Authorize]` or `[Authorize(Roles = "Seller")]`. A shared library for this (`shared/Common`) is still an open team decision.

## 4. Database

- Use `main_db` and prefix every table with the service name (`property_*`), so the three services never touch each other's tables. Only Identity uses `auth_db`.
- `DbContext`, configurations and migrations live in Infrastructure; the API only calls the registration method. Follow `services/Identity/Infrastructure/PostgreSql/`.
- Migrations, from the repository root: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project services/$S/Infrastructure --startup-project services/$S/API` and `dotnet ef database update` with the same two options.
- The local database runs in Docker (`docker compose up -d postgres` in `docker/`); from the Dev Container it is `host.docker.internal:5432`.

## 5. Tests

Put the tests in `services/$S/Tests`. Once the project is in `RealEstate.slnx`, CI runs it on every pull request (`dotnet test RealEstate.slnx`). Test the domain rules, the services with a fake repository, and the HTTP API in memory with `WebApplicationFactory<Program>` (see `services/Notification/Tests/NotificationsApiTests.cs`). Keep at least one test for `GET /health`.

## 6. Run with the gateway

1. Start the service: `dotnet run` in `services/$S/API` (port 5002).
2. Start the gateway: `dotnet run` in `gateway/Gateway.Api` (port 5000), or `docker compose up -d gateway` in `docker/`.
3. Open `http://localhost:5000/health/ready`: your cluster must say `Healthy`.
4. Call your API through the gateway: `http://localhost:5000/api/properties`.

New path prefixes (not in the table above) need a new route in `gateway/Gateway.Api/appsettings.json` and a test in `gateway/Gateway.Api.Tests`. Ask Nikola, who owns the gateway.

## 7. Docker (when the service is ready for Compose)

1. Copy `services/Notification/Dockerfile` and `Dockerfile.dockerignore` into `services/$S/` and replace `Notification` with your service name. The build context is the repository root.
2. Add a service to `docker/docker-compose.yaml` (name `property-api`, container `re-property`, `depends_on` Postgres with `condition: service_healthy`, connection string and `Jwt__Key` through `environment`).
3. Point the gateway to it: `PROPERTY_URL=http://property-api:8080/` in `docker/.env`.

## Checklist before the pull request

- [ ] Five projects in `services/$S/`, all in `RealEstate.slnx`, and Core has no packages
- [ ] `GET /health` answers `200 Healthy`
- [ ] Routes without `/api`, port 500x as in the table
- [ ] Errors as ProblemDetails
- [ ] Tables prefixed, migrations in Infrastructure
- [ ] `dotnet build RealEstate.slnx` and `dotnet test RealEstate.slnx` pass
- [ ] The service is reachable through the gateway (`/health/ready` says `Healthy`)
- [ ] `services/$S/README.md` describes the endpoints and settings
- [ ] Branch from `develop`, pull request to `develop`
