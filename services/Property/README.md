# Property Service

Properties: data, images, base and selling price, statuses and search. The only service that changes a property's status.

Statuses: Draft → OpenForBrokers → Represented → Listed → Sold (a failed sale goes back from Listed to Represented).

## Projects

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Property.Core` | `Entities/`, `Enums/`, `Interfaces/IPropertyRepository`, `Exceptions/`; no NuGet packages | nothing |
| `App/` | `Property.App` | `Services/SellerPropertyService`, `DTOs/` (`PropertyDetailsRequest`, `SellerPropertyResponse`) | Core, `shared/Contracts` |
| `Infrastructure/` | `Property.Infrastructure` | `Data/`: `PropertyDbContext`, `Configurations/`, `Migrations/`, `Repositories/PropertyRepository`, `AddPostgreSqlServices` | Core |
| `API/` | `Property.Api` | `Program.cs`, `Controllers/SellerPropertiesController`, `Errors/PropertyExceptionHandler`, `Property.Api.http` (sample requests) | App, Infrastructure, `shared/Common` |
| `Tests/` | `Property.Tests` | xUnit tests, the API in memory (`PropertyApiFactory`) | API |

## Model (`Core`)

`Entities/RealEstateProperty` (named so because `Property` is the root namespace) is the property; `Entities/PropertyDetails` holds everything the seller fills in and checks it in `Validate(currentYear)`.

| Group | Fields | Public? |
|---|---|---|
| Basic | `Title` (5–120), `Description` (20–4000), `Type` (`Apartment`, `House`, `Commercial`, `Land`) | yes |
| Location | `City`, `Municipality` (2–100) | yes |
| | `Address` (3–200) | **no**: never in a public answer |
| Space | `AreaM2` (> 0, ≤ 1,000,000), `Rooms` (0.5–50 in steps of 0.5), `Floor` (-2–200, 0 = ground floor), `TotalFloors` (1–200), `YearBuilt` (1800 – this year + 5) | yes |
| Condition and equipment | `Heating` (`None`, `District`, `GasBoiler`, `Electric`, `StorageHeater`, `HeatPump`, `SolidFuel`), `Condition` (`New`, `Renovated`, `Good`, `NeedsRenovation`, `UnderConstruction`), `IsFurnished`, `HasElevator`, `HasTerrace`, `HasParking` | yes |
| Legal | `IsRegistered` (uknjiženo) | yes |
| Price | `ExpectedPrice` (EUR, > 0, ≤ 1,000,000,000) | **no**: only the seller |
| | `AgreedPrice` (from the accepted broker offer, set with the broker) | yes, from Represented on |
| Other | `Status`, `RepresentingBrokerId`, `CreatedAt`, `UpdatedAt`, `OpenedForBrokersAt`, `RepresentedAt`, `ListedAt`, `SoldAt` | status yes |
| | `SellerId` | **no** |

Rules by type: an apartment needs `Rooms`, `Floor` and `TotalFloors`; a house needs `Rooms` and has no `Floor`; apartments, houses and commercial spaces need `Heating` and `Condition`; land has none of `Rooms`, `Floor`, `TotalFloors`, `YearBuilt`, `Heating`, `Condition`. Text is trimmed. Broken rules throw `BusinessRuleViolationException` with all errors by field (→ 400).

Statuses change only through methods, each allowed from one status (otherwise `PropertyStatusConflictException` → 409):

| Method | From → to | Who calls it (ticket) |
|---|---|---|
| `Create(sellerId, details, now)` | → Draft | seller (PR-3) |
| `UpdateDetails(details, now)` | Draft only | seller (PR-3) |
| `OpenForBrokers(now)` | Draft → OpenForBrokers | seller (PR-3) |
| `AssignBroker(brokerId, agreedPrice, now)` | OpenForBrokers → Represented | `BrokerContractSigned` (PR-6) |
| `MarkListed(now)` | Represented → Listed | `AuctionOpened` (PR-8) |
| `MarkSold(now)` | Listed → Sold | `SaleCompleted` (PR-8) |
| `ReturnToBroker(now)` | Listed → Represented | `SaleFailed` (PR-8) |

Table `property_properties`: enums as text, prices `numeric(12,2)`, area `numeric(9,2)`, rooms `numeric(3,1)`, indexes on `Status`, `City`, `SellerId`, `RepresentingBrokerId`, and PostgreSQL's `xmin` as the row version (two changes at once cannot overwrite each other).

## Endpoints

Through the gateway the path starts with `/api` (`http://localhost:5000/api/properties/...`); the gateway removes it, so the controllers use `[Route("properties")]`. Enums are text in JSON (`"type": "Apartment"`). Sample requests: `API/Property.Api.http`.

| Method | Path | Who | What | Answers |
|---|---|---|---|---|
| `POST` | `/properties` | Seller | new property in Draft (body: the fields above) | 201 + `Location`, 400 |
| `GET` | `/properties/mine` | Seller | my properties, newest first, every status | 200 |
| `GET` | `/properties/mine/{id}` | Seller (owner) | one of mine, with address and expected price | 200, 404 |
| `PUT` | `/properties/{id}` | Seller (owner) | replace the details, only while Draft | 200, 400, 404, 409 |
| `DELETE` | `/properties/{id}` | Seller (owner) | delete, only while Draft | 204, 404, 409 |
| `POST` | `/properties/{id}/open-for-brokers` | Seller (owner) | Draft → OpenForBrokers, then publishes `PropertyOpenedForBrokers` (`PropertyId`, `SellerId`, `Title`, `City`) | 200, 404, 409 |

- No token → 401, another role → 403 (ProblemDetails from `shared/Common`).
- Another seller's property answers **404**, not 403, so nobody learns that it exists.
- Errors are ProblemDetails (`API/Errors/PropertyExceptionHandler`): broken rules → 400 with `errors` by field (`Title`, `Rooms`, ...), not found → 404, wrong status → 409 (`detail` says why), changed by someone else at the same moment (`xmin`) → 409.
- The event is published after saving. If RabbitMQ is down the property still opens and the error is logged (no outbox).

## Run

```bash
docker compose up -d postgres            # in docker/
dotnet run --project services/Property/API   # http://localhost:5002
```

- `GET /health`: `Healthy` when the service runs and reaches the database, otherwise `503 Unhealthy`. The gateway checks it every 10 s.
- API page (Development): `http://localhost:5002/api`.

## Settings

| Setting | Where | Value |
|---|---|---|
| `ConnectionStrings:MainDb` | `appsettings.Development.json`, Docker `ConnectionStrings__MainDb` | `main_db`; the service does not start without it |
| `Jwt:Key` | `appsettings.Development.json`, Docker `Jwt__Key` | the same key as Identity, at least 32 characters |
| `RabbitMq:Host`, `Port`, `VirtualHost` | `appsettings.json` (`localhost`, `5672`, `/`), Docker `RabbitMq__Host=rabbitmq` | where to publish events |
| `RabbitMq:Username`, `Password` | `appsettings.Development.json` (`realestate` / `realestate`), Docker env | required; the service does not start without them |

## Database

- `main_db`, every table starts with `property_`; the migration history is in `__EFMigrationsHistory_Property`, separate from Brokerage and Sales.
- Migrations, from the repository root:

  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project services/Property/Infrastructure --startup-project services/Property/API --output-dir Data/Migrations
  dotnet ef database update      --project services/Property/Infrastructure --startup-project services/Property/API
  ```

## Tests

`dotnet test services/Property/Tests` (84 tests): the field rules (`PropertyDetailsTests`), creating, editing and the order of the statuses (`RealEstatePropertyTests`), the seller's actions with a fake repository and publisher (`SellerPropertyServiceTests`), the endpoints over HTTP with real tokens (`SellerPropertiesApiTests`: 401, 403, 201, 400 by field, 404 for another seller, 409 after publishing, the event), the EF model (`DatabaseModelTests`: the migrations match the model, every table starts with `property_`, enums are text) and hosting (`HostingTests`). No database or RabbitMQ is needed: `PropertyApiFactory` swaps the repository and the event publisher for fakes (`Tests/Fakes.cs`), uses MassTransit's in-memory test harness, makes tokens with the test key (`TestTokens`), points the connection string to a closed port and leaves the database out of `/health`, except in the test that checks a database that is down.
