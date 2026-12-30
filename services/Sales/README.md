# Sales Service

Auctions and the agreement between the broker and the buyer. Port 5004.

Database: `main_db` (tables `sales_*`)

The service saves which broker can sell which property. Auctions and bids do not exist yet.

## Structure

| Folder | Project | Contents |
|---|---|---|
| `API/` | `Sales.Api` | `Program.cs`, the event consumer and the services with the business rules. |
| `Core/` | `Sales.Core` | The `AuctionProperty` entity and its repository interface, `IRepository` and exceptions. No NuGet packages. |
| `Infrastructure/` | `Sales.Infrastructure` | PostgreSQL: tables, migrations and repositories over EF Core. |

## Events

| Event | Result |
|---|---|
| `BrokerContractSigned` | Saves the property, its seller and its broker in `sales_auction_properties`. A repeated event changes nothing. |

The service reads the queue `sales-events`. Retries and the error queue are in `shared/Common/README.md`.

## Endpoints

| Method | Path | Answer |
|---|---|---|
| `GET` | `/health` | `200 Healthy`, or `503 Unhealthy` when the database is down |

## Settings

| Key | Meaning |
|---|---|
| `ConnectionStrings:MainDb` | Database. Required. |
| `Jwt:Key` | Key of the access tokens, the same as in Identity. Required. |
| `StorageQueue:ConnectionString` | Storage account with the event queues. Required. |

`appsettings.Development.json` has the local values.

## First start

1. Start the database and the queues with `docker compose up -d postgres azurite` in `docker/`.
2. Apply the migrations from the repository root:
   `dotnet ef database update --project services/Sales/Infrastructure --startup-project services/Sales/API`
3. Start the service from the `API/` folder with `dotnet run`.
