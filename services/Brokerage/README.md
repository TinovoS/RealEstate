# Brokerage Service

Broker offers to the seller, choosing a broker, the representation contract and broker statistics.

Flow (Phase 2): Property publishes `PropertyOpenedForBrokers` → brokers send offers (BR-2) → the seller picks one (BR-3) → the broker confirms and Brokerage publishes `BrokerContractSigned` (BR-4) → Property moves the property to Represented (PR-6).

## Projects

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Brokerage.Core` | `Entities/OpenProperty`, `Interfaces/IOpenPropertyRepository`; no NuGet packages | nothing |
| `App/` | `Brokerage.App` | `Services/` (`OpenPropertyService`) | Core, `shared/Contracts` |
| `Infrastructure/` | `Brokerage.Infrastructure` | `Data/`: `BrokerageDbContext`, `Configurations/`, `Migrations/`, `Repositories/OpenPropertyRepository`, `AddPostgreSqlServices` | Core |
| `API/` | `Brokerage.Api` | `Program.cs`, `Consumers/PropertyOpenedForBrokersConsumer`, `Brokerage.Api.http` (sample requests) | App, Infrastructure, `shared/Common` |
| `Tests/` | `Brokerage.Tests` | xUnit tests, the API in memory (`BrokerageApiFactory`) | API |

## Properties open for brokers

Brokerage keeps its own copy of every property opened for brokers, so later tickets can check offers without calling the Property service (services talk through events, not HTTP).

- `PropertyOpenedForBrokersConsumer` (queue `brokerage-property-opened-for-brokers`) → `OpenPropertyService.RecordAsync` → table `brokerage_open_properties`: `PropertyId` (key, the id from Property), `SellerId` (index), `Title` (≤ 120), `City` (≤ 100), `OpenedAt`.
- RabbitMQ can deliver an event more than once, so a repeated event is ignored and only logged (`AddIfNewAsync`). Two copies at the same moment are caught by the primary key (unique violation → ignored).
- If saving fails, MassTransit tries again after 1, 5 and 15 s, then moves the message to `brokerage-property-opened-for-brokers_error`.

## Endpoints

None yet besides `GET /health` (offers come in BR-2). The gateway already sends `/api/broker-offers/...`, `/api/contracts/...` and `/api/brokerage/...` here, removing `/api`.

## Run

```bash
docker compose up -d postgres rabbitmq       # in docker/
dotnet run --project services/Brokerage/API   # http://localhost:5003
```

- `GET /health`: `Healthy` when the service runs and reaches the database, otherwise `503 Unhealthy`; `Degraded` (200) while RabbitMQ is down. The gateway checks it every 10 s.
- API page (Development): `http://localhost:5003/api`.

## Settings

| Setting | Where | Value |
|---|---|---|
| `ConnectionStrings:MainDb` | `appsettings.Development.json`, Docker `ConnectionStrings__MainDb` | `main_db`; the service does not start without it |
| `Jwt:Key` | `appsettings.Development.json`, Docker `Jwt__Key` | the same key as Identity, at least 32 characters |
| `RabbitMq:Host`, `Port`, `VirtualHost` | `appsettings.json` (`localhost`, `5672`, `/`), Docker `RabbitMq__Host=rabbitmq` | where the events come from |
| `RabbitMq:Username`, `Password` | `appsettings.Development.json` (`realestate` / `realestate`), Docker env | required; the service does not start without them |

## Database

- `main_db`, every table starts with `brokerage_`; the migration history is in `__EFMigrationsHistory_Brokerage`, separate from Property and Sales.
- Migrations, from the repository root:

  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project services/Brokerage/Infrastructure --startup-project services/Brokerage/API --output-dir Data/Migrations
  dotnet ef database update      --project services/Brokerage/Infrastructure --startup-project services/Brokerage/API
  ```

## Tests

`dotnet test services/Brokerage/Tests` (13 tests): the open property (`OpenPropertyTests`), the event through an in-memory bus, a repeated event and the queue name (`PropertyOpenedForBrokersConsumerTests`), the EF model (`DatabaseModelTests`: the migrations match the model, every table starts with `brokerage_`, its own migration history) and hosting (`HostingTests`: `/health`, a database that is down, 404 as ProblemDetails, no connection string). No database or RabbitMQ is needed: `BrokerageApiFactory` swaps the repository for a fake (`Tests/Fakes.cs`), uses MassTransit's in-memory test harness, points the connection string to a closed port and leaves the database out of `/health`, except in the test that checks a database that is down.
