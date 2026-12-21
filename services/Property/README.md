# Property Service

Properties: data, images, base and selling price, statuses and search. The only service that changes a property's status.

Statuses: Draft → OpenForBrokers → Represented → Listed → Sold (a failed sale goes back from Listed to Represented).

## Projects

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Property.Core` | entities, domain rules, repository interfaces, exceptions; no NuGet packages | nothing |
| `App/` | `Property.App` | services and DTOs | Core, `shared/Contracts` |
| `Infrastructure/` | `Property.Infrastructure` | `Data/`: `PropertyDbContext`, `AddPostgreSqlServices`, later migrations and repositories | Core |
| `API/` | `Property.Api` | `Program.cs`, controllers | App, Infrastructure, `shared/Common` |
| `Tests/` | `Property.Tests` | xUnit tests, the API in memory (`PropertyApiFactory`) | API |

## Run

```bash
docker compose up -d postgres            # in docker/
dotnet run --project services/Property/API   # http://localhost:5002
```

- `GET /health`: `Healthy` when the service runs and reaches the database, otherwise `503 Unhealthy`. The gateway checks it every 10 s.
- API page (Development): `http://localhost:5002/api`.
- Through the gateway: `http://localhost:5000/api/properties/...` (the gateway removes `/api`, so controllers use `[Route("properties")]`).

## Settings

| Setting | Where | Value |
|---|---|---|
| `ConnectionStrings:MainDb` | `appsettings.Development.json`, Docker `ConnectionStrings__MainDb` | `main_db`; the service does not start without it |
| `Jwt:Key` | `appsettings.Development.json`, Docker `Jwt__Key` | the same key as Identity, at least 32 characters |

## Database

- `main_db`, every table starts with `property_`; the migration history is in `__EFMigrationsHistory_Property`, separate from Brokerage and Sales.
- Migrations, from the repository root:

  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project services/Property/Infrastructure --startup-project services/Property/API --output-dir Data/Migrations
  dotnet ef database update      --project services/Property/Infrastructure --startup-project services/Property/API
  ```

## Tests

`dotnet test services/Property/Tests`. No database is needed: `PropertyApiFactory` points the connection string to a closed port and leaves the database out of `/health`, except in the test that checks a database that is down.
