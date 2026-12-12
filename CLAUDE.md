# RealEstate

Seminar project (Software Development 2): a platform for brokering real estate sales. It has four .NET 10 microservices, a YARP gateway, an Angular frontend and PostgreSQL. The overview for people is in `README.md`.

## Structure

| Path | Part |
|---|---|
| `services/Identity/` | Identity service (`API`, `Core`, `Infrastructure`): registration, login, JWTs, profiles. Only this service uses `auth_db`. |
| `services/Property/` | Property service (no code yet): properties, images, prices, statuses `Draft → OpenForBrokers → Represented → Listed → Sold`. Uses `main_db`, tables `property_*`. |
| `services/Brokerage/` | Brokerage service (no code yet): broker offers, broker choice, representation contract. Uses `main_db`, tables `brokerage_*`. |
| `services/Sales/` | Sales service (no code yet): buyer offers, counteroffers, sales. Uses `main_db`, tables `sales_*`. |
| `gateway/Gateway.Api/` | YARP API Gateway (port 5000): the single entry point for the frontend. It forwards by route prefix and handles CORS. |
| `shared/Contracts/` | Shared event classes between services (empty). |
| `frontend/` | Angular SPA (no code yet). |
| `docker/` | `docker-compose.yaml` (Postgres 18 `re-postgres`, pgAdmin `re-pgadmin`), `postgres/init.sql` (creates `auth_db` and `main_db`), `.env.example`. |
| `docs/` | Architecture proposal and team agreements. |
| `.github/workflows/` | CI (`build.yml`) and the check that keeps `main` locked (`locked-main.yml`). |
| `.devcontainer/` | Dev Container with the .NET 10 SDK. |
| `RealEstate.slnx`, `Directory.Build.props`, `.editorconfig`, `dotnet-tools.json` | Solution, shared MSBuild settings, formatting, local `dotnet-ef`. |

## Identity service (`services/Identity/`, port 5001)

Dependencies point to Core: `API` → `Core` + `Infrastructure`, `Infrastructure` → `Core`.

| Project | Contents |
|---|---|
| `Core/` (`Identity.Core`) | The `UserAccount` entity and `IUserAccountRepository`, the base `IRepository`, `UserRole` and the exceptions. No NuGet packages. |
| `Infrastructure/` (`Identity.Infrastructure`) | `PostgreSql/`: `AuthenticationDbContext`, the base `Repository<T>`, `UserAccountRepository`, the migrations and `AddPostgreSqlServices`. |
| `API/` (`Identity.Api`) | `Program.cs`, `UserAccessTokenOptions`, and the `Controllers`, `Services`, `Models` and `Utilities` folders. |

## Gateway (`gateway/Gateway.Api/`, port 5000)

- `Program.cs`: CORS (default policy, origins from `Cors:AllowedOrigins`, any method and header, no credentials) → `AddReverseProxy().LoadFromConfig("ReverseProxy")` → `UseCors()` before the proxy (the gateway answers preflight requests itself) → `MapHealthChecks("/health")` → `MapReverseProxy()`. No authentication, controllers, Swagger or database.
- `appsettings.json`: `Cors:AllowedOrigins` = `http://localhost:4200`. `ReverseProxy` has 9 routes (`/api/<prefix>/{**catch-all}`, each with the `PathRemovePrefix: /api` transform, because the services have no `/api` prefix) and 4 clusters (`identity`, `property`, `brokerage`, `sales`), each with destination `d1` on `localhost:5001–5004`. In Docker Compose the address is overridden with env, e.g. `ReverseProxy__Clusters__identity__Destinations__d1__Address=http://identity-api:8080/`. `Cors:AllowedOrigins` must never be `*`.
- Package `Yarp.ReverseProxy` 2.3.0 (no net10 target, runs through net8). A service that is down → 502; an unknown path → 404. Sample requests: `Gateway.Api.http`.
- Tests: `gateway/Gateway.Api.Tests` (xUnit, `WebApplicationFactory<Program>`). They run in memory and need no database or running services, so CI runs them: route config and `/api` stripping, CORS preflight, `/health`, 404, 502, and forwarding of path, query and `Authorization` to a fake Kestrel backend.
