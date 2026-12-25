# Brokerage Service

Broker offers to the seller, choosing a broker, the representation contract and broker statistics.

Flow (Phase 2): Property publishes `PropertyOpenedForBrokers` → brokers send offers (BR-2) → the seller picks one (BR-3) → the broker confirms and Brokerage publishes `BrokerContractSigned` (BR-4) → Property moves the property to Represented (PR-6).

## Projects

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Brokerage.Core` | `Entities/` (`OpenProperty`, `BrokerOffer`), `Enums/BrokerOfferStatus`, `Interfaces/` (`IOpenPropertyRepository`, `IBrokerOfferRepository`), `Exceptions/`; no NuGet packages | nothing |
| `App/` | `Brokerage.App` | `Services/` (`OpenPropertyService`, `BrokerOfferService`), `DTOs/` | Core, `shared/Contracts` |
| `Infrastructure/` | `Brokerage.Infrastructure` | `Data/`: `BrokerageDbContext`, `Configurations/`, `Migrations/`, `Repositories/` (`OpenPropertyRepository`, `BrokerOfferRepository`), `AddPostgreSqlServices` | Core |
| `API/` | `Brokerage.Api` | `Program.cs`, `Controllers/BrokerOffersController`, `Consumers/PropertyOpenedForBrokersConsumer`, `Errors/BrokerageExceptionHandler`, `Brokerage.Api.http` (sample requests) | App, Infrastructure, `shared/Common` |
| `Tests/` | `Brokerage.Tests` | xUnit tests, the API in memory (`BrokerageApiFactory`) | API |

## Properties open for brokers

Brokerage keeps its own copy of every property opened for brokers, so later tickets can check offers without calling the Property service (services talk through events, not HTTP).

- `PropertyOpenedForBrokersConsumer` (queue `brokerage-property-opened-for-brokers`) → `OpenPropertyService.RecordAsync` → table `brokerage_open_properties`: `PropertyId` (key, the id from Property), `SellerId` (index), `Title` (≤ 120), `City` (≤ 100), `OpenedAt`.
- RabbitMQ can deliver an event more than once, so a repeated event is ignored and only logged (`AddIfNewAsync`). Two copies at the same moment are caught by the primary key (unique violation → ignored).
- If saving fails, MassTransit tries again after 1, 5 and 15 s, then moves the message to `brokerage-property-opened-for-brokers_error`.

## Broker offers (BR-2)

`Entities/BrokerOffer` (table `brokerage_broker_offers`, foreign key to `brokerage_open_properties`):

| Field | Rule |
|---|---|
| `PropertyId` | a property Brokerage knows as open for brokers, otherwise 404 |
| `Amount` | the price (EUR) the broker expects to get for the seller: > 0, ≤ 1,000,000,000, at most 2 decimals; `numeric(12,2)` |
| `Message` | to the seller, 10–2000 characters, trimmed |
| `ValidUntil` | in the future, at most 90 days ahead |
| `Status` | `Pending` → `Withdrawn` (broker), `Expired`; `Accepted` / `Rejected` come with BR-3. Stored as text |
| `CreatedAt`, `ClosedAt`, `BrokerId` | set by the service |

- **One active offer per broker and property.** Active = `Pending` and `ValidUntil` still in the future. A second one → 409. The service checks it, and a partial unique index (`PropertyId`, `BrokerId`) where `Status = 'Pending'` also stops two requests sent at the same moment (unique violation → 409).
- **Expiry needs no background job:** a pending offer past `ValidUntil` is shown as `Expired` (`StatusAt(now)`). When the broker sends a new offer for the same property, the old one is stored as `Expired` first, then the new one is added.
- After withdrawing, the broker may send a new offer. Other brokers can send their own offers for the same property at any time.
- Broken rules throw `BusinessRuleViolationException` with all errors by field (→ 400), also for `PropertyId`.
- `xmin` is the row version, so withdrawing and the seller's choice (BR-3) cannot overwrite each other (→ 409).

## Endpoints

Through the gateway the path starts with `/api` (`http://localhost:5000/api/broker-offers/...`); the gateway removes it. The gateway also sends `/api/contracts/...` and `/api/brokerage/...` here. Enums are text in JSON. Sample requests: `API/Brokerage.Api.http`.

| Method | Path | Who | What | Answers |
|---|---|---|---|---|
| `POST` | `/broker-offers` | Broker | new offer, body `{ propertyId, amount, message, validUntil }` | 201 + `Location`, 400, 404, 409 |
| `GET` | `/broker-offers/mine` | Broker | my offers, newest first, every status, with the property's title and city | 200 |
| `GET` | `/broker-offers/mine/{id}` | Broker (author) | one of mine | 200, 404 |
| `POST` | `/broker-offers/{id}/withdraw` | Broker (author) | take back an active offer | 200, 404, 409 |

- No token → 401, another role → 403.
- Another broker's offer answers **404**, not 403, so nobody learns that it exists.
- Errors are ProblemDetails (`API/Errors/BrokerageExceptionHandler`): broken rules → 400 with `errors` by field, property not open / offer not found → 404, second active offer or not active any more → 409 (`detail` says why).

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

`dotnet test services/Brokerage/Tests` (47 tests): the offer rules, expiry and withdrawing (`BrokerOfferTests`), the offer endpoints over HTTP with real tokens (`BrokerOffersApiTests`: 401, 403, 201, 400 by field, 404, 409 for a second active offer, two brokers, a new offer after withdrawing or after expiry, another broker's offer 404), the open property (`OpenPropertyTests`), the event through an in-memory bus, a repeated event and the queue name (`PropertyOpenedForBrokersConsumerTests`), the EF model (`DatabaseModelTests`: the migrations match the model, every table starts with `brokerage_`, its own migration history, the partial unique index for one pending offer, a new offer is inserted) and hosting (`HostingTests`: `/health`, a database that is down, 404 as ProblemDetails, no connection string). No database or RabbitMQ is needed: `BrokerageApiFactory` swaps the repositories for fakes (`Tests/Fakes.cs`; the offer fake also refuses two pending offers like the index) and the clock, makes tokens with the test key (`TestTokens`, `CreateClientAs(userId, role)`), uses MassTransit's in-memory test harness, points the connection string to a closed port and leaves the database out of `/health`, except in the test that checks a database that is down.
