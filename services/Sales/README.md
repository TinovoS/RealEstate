# Sales Service

Auctions and the agreement between the broker and the buyer. Port 5004.

Database: `main_db` (tables `sales_*`)

The service saves which broker can sell which property. Brokers open auctions, and buyers bid in them. The service closes an auction after its end. Then the broker chooses a buyer, and both say "Yes" or "No".

## Structure

| Folder | Project | Contents |
|---|---|---|
| `API/` | `Sales.Api` | Controllers, requests and responses, the event consumer, the background job and the services with the business rules. |
| `Core/` | `Sales.Core` | The `AuctionProperty`, `Auction`, `AuctionBid` and `Transaction` entities and their repository interfaces, `IRepository` and exceptions. No NuGet packages. |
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
| `SaleFailed` | An auction has ended without bids, or the broker ended it without a sale. The property goes back to its broker. |
| `ContactExchanged` | The broker and the buyer both said "Yes". Each gets the email of the other. |

The service reads the queue `sales-events`. Retries and the error queue are in `shared/Common/README.md`.

## Background job

`SalesBackgroundService` runs when the service starts, and then every minute. It closes the ended auctions, and it sends the contacts of agreed transactions. A failure of one job does not stop the other.

Each job sends the events first and saves `ClosedAt` or `ContactsSentAt` last. So when the queue is down, the next minute tries again. In rare cases, a person gets the email twice.

Auctions and transactions have a version, the PostgreSQL column `xmin`. A save fails with a conflict when the row changed after the service read it.

On Azure, the service sleeps when nobody uses it. It then closes the ended auctions when it wakes up. Bids are not affected, because each bid is checked against the end time.

## Choice of the buyer

1. The auction closes. The broker sees the highest bid of each buyer and chooses one. It does not have to be the highest bid.
2. The choice creates a transaction with the status `WaitingForAnswers`.
3. The broker and the buyer each say "Yes" or "No".

| Answers | Status | Result |
|---|---|---|
| Two "Yes" | `Agreed` | Both get the contact of the other by email, within a minute. |
| One "No" | `Declined` | The broker chooses again, or ends the auction without a sale. |

The status is not stored. It follows from the saved answers. An auction has at most one transaction that is not declined, and a unique index in the database checks this.

An auction that ends without a sale has `FailedAt`. Only then can the property have a new auction.

The broker and the buyer see the price. The seller gets only the status.

## Endpoints

| Method | Path | Answer |
|---|---|---|
| `GET` | `/health` | `200 Healthy`, or `503 Unhealthy` when the database is down |
| `POST` | `/auctions` | Broker only. Opens an auction and returns it with `201`. |
| `GET` | `/auctions` | Returns the open auctions, the first to end first. |
| `GET` | `/auctions/property/{propertyId}` | Returns the newest auction of a property, open or ended. `404` when it never had one. |
| `GET` | `/auctions/{id}/bids` | Buyer only. Returns the amount and time of each bid, the highest first. `isMine` marks the caller's bids. |
| `GET` | `/auctions/{id}/buyers` | Broker only. Returns the highest bid of each buyer, the highest first. |
| `POST` | `/auctions/{id}/end-without-sale` | Broker only. Ends a closed auction without a sale. Returns `204`. |
| `POST` | `/bids` | Buyer only. Places a bid and returns it with `201`. |
| `POST` | `/bids/{id}/choose` | Broker only. Chooses the buyer of a bid and returns the transaction with `201`. |
| `GET` | `/transactions` | Broker and buyer. Returns the caller's transactions, the newest first. |
| `POST` | `/transactions/{id}/accept` | Broker and buyer. Says "Yes" and returns the transaction. |
| `POST` | `/transactions/{id}/decline` | Broker and buyer. Says "No" and returns the transaction. |
| `GET` | `/transactions/property/{propertyId}/status` | Seller only. Returns only the status, for example `"Agreed"`. |

`POST /auctions` takes `propertyId`, `startingPrice` and `minimumStep`. Prices are whole euros, from 1 to 1,000,000,000.

| Answer | Reason |
|---|---|
| `400` | A field is missing or wrong. |
| `403` | The user is not a broker. |
| `404` | The property does not exist, or another broker represents it. |
| `409` | The last auction of the property did not end without a sale. |

`POST /bids` takes `auctionId` and `amount`. The first bid is at least the starting price. Each next bid is at least the highest bid plus the minimum step.

| Answer | Reason |
|---|---|
| `400` | A field is missing or wrong. |
| `403` | The user is not a buyer. |
| `404` | The auction does not exist. |
| `409` | The auction has ended, the bid is too low, or another bid came first. |

Each bid has the next number in its auction, and the number is unique. So the database saves only one of two bids at the same time.

Buyers do not see who placed a bid. Only the broker of the auction gets the buyers, from `/auctions/{id}/buyers`. Sellers get `403`, because the seller must not see the price.

The endpoints for the choice and the answers return these errors:

| Answer | Reason |
|---|---|
| `403` | The user has the wrong role. |
| `404` | The auction, bid or transaction does not exist, or it belongs to another user. |
| `409` | The auction is not closed yet, it has a chosen buyer, or it ended without a sale. |
| `409` | The answer is already final, or the other side answered at the same time. |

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
