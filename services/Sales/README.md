# Sales Service

Auctions and the agreement between the broker and the buyer. Port 5004.

Database: `main_db` (tables `sales_*`)

The service saves which broker can sell which property. Brokers open auctions, and buyers bid in them. The service closes an auction after its end.

## Structure

| Folder | Project | Contents |
|---|---|---|
| `API/` | `Sales.Api` | Controllers, requests and responses, the event consumer, the closing job and the services with the business rules. |
| `Core/` | `Sales.Core` | The `AuctionProperty`, `Auction` and `AuctionBid` entities and their repository interfaces, `IRepository` and exceptions. No NuGet packages. |
| `Infrastructure/` | `Sales.Infrastructure` | PostgreSQL: tables, migrations and repositories over EF Core. |

## Events

| Event | Result |
|---|---|
| `BrokerContractSigned` | Saves the property, its seller, its broker and the broker's email in `sales_auction_properties`. A repeated event changes nothing. |

The service publishes these events:

| Event | When |
|---|---|
| `AuctionOpened` | A broker opens an auction. |
| `AuctionClosed` | An auction has ended. It has the number of bids and the broker's email. |
| `SaleFailed` | An auction has ended without bids. The property goes back to its broker. |

The service reads the queue `sales-events`. Retries and the error queue are in `shared/Common/README.md`.

## Closing of auctions

`AuctionClosingService` closes the ended auctions when the service starts, and then every minute. It sends the events first and saves `ClosedAt` last. So when the queue is down, the auction stays and the next minute tries again. In rare cases, the broker gets the email twice.

Each auction has a version, the PostgreSQL column `xmin`. A save fails with a conflict when the auction changed after the service read it.

On Azure, the service sleeps when nobody uses it. It then closes the ended auctions when it wakes up. Bids are not affected, because each bid is checked against the end time.

## Endpoints

| Method | Path | Answer |
|---|---|---|
| `GET` | `/health` | `200 Healthy`, or `503 Unhealthy` when the database is down |
| `POST` | `/auctions` | Broker only. Opens an auction and returns it with `201`. |
| `GET` | `/auctions` | Returns the open auctions, the first to end first. |
| `GET` | `/auctions/property/{propertyId}` | Returns the newest auction of a property, open or ended. `404` when it never had one. |
| `GET` | `/auctions/{id}/bids` | Buyer only. Returns the amount and time of each bid, the highest first. `isMine` marks the caller's bids. |
| `POST` | `/bids` | Buyer only. Places a bid and returns it with `201`. |

`POST /auctions` takes `propertyId`, `startingPrice` and `minimumStep`. Prices are whole euros, from 1 to 1,000,000,000.

| Answer | Reason |
|---|---|
| `400` | A field is missing or wrong. |
| `403` | The user is not a broker. |
| `404` | The property does not exist, or another broker represents it. |
| `409` | The property has an open auction, or its last auction has bids. |

`POST /bids` takes `auctionId` and `amount`. The first bid is at least the starting price. Each next bid is at least the highest bid plus the minimum step.

| Answer | Reason |
|---|---|
| `400` | A field is missing or wrong. |
| `403` | The user is not a buyer. |
| `404` | The auction does not exist. |
| `409` | The auction has ended, the bid is too low, or another bid came first. |

Each bid has the next number in its auction, and the number is unique. So the database saves only one of two bids at the same time.

No answer shows who placed a bid. Brokers and sellers get `403`, because the seller must not see the price.

## Settings

| Key | Meaning |
|---|---|
| `ConnectionStrings:MainDb` | Database. Required. |
| `Jwt:Key` | Key of the access tokens, the same as in Identity. Required. |
| `StorageQueue:ConnectionString` | Storage account with the event queues. Required. |
| `Auction:Duration` | Length of an auction, from 1 minute to 90 days. The default is 7 days. |

`appsettings.Development.json` has the local values. For a demo, start the service with `Auction__Duration=00:05:00`. New auctions then end after 5 minutes.

## First start

1. Start the database and the queues with `docker compose up -d postgres azurite` in `docker/`.
2. Apply the migrations from the repository root:
   `dotnet ef database update --project services/Sales/Infrastructure --startup-project services/Sales/API`
3. Start the service from the `API/` folder with `dotnet run`.
