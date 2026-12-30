# Brokerage Service

Broker offers to the seller, choosing a broker, the representation contract and broker statistics.

Flow (Phase 2): Property publishes `PropertyOpenedForBrokers` → brokers send offers (BR-2) → the seller picks one (BR-3) → the broker confirms and Brokerage publishes `BrokerContractSigned` (BR-4) → Property moves the property to Represented (PR-6).

## Projects

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Brokerage.Core` | `Entities/` (`OpenProperty`, `BrokerOffer`, `RepresentationContract`), `Enums/BrokerOfferStatus`, `Interfaces/` (`IOpenPropertyRepository`, `IBrokerOfferRepository`, `IContractRepository`), `Exceptions/`; no NuGet packages | nothing |
| `App/` | `Brokerage.App` | `Services/` (`OpenPropertyService`, `BrokerOfferService`, `SellerOfferService`, `ContractService`), `DTOs/` | Core, `shared/Contracts` |
| `Infrastructure/` | `Brokerage.Infrastructure` | `Data/`: `BrokerageDbContext`, `Configurations/`, `Migrations/`, `Repositories/` (`OpenPropertyRepository`, `BrokerOfferRepository`, `ContractRepository`), `AddPostgreSqlServices` | Core |
| `API/` | `Brokerage.Api` | `Program.cs`, `Controllers/` (`BrokerOffersController`, `SellerOffersController`, `ContractsController`), `Consumers/PropertyOpenedForBrokersConsumer`, `Errors/BrokerageExceptionHandler`, `Brokerage.Api.http` (sample requests) | App, Infrastructure, `shared/Common` |
| `Tests/` | `Brokerage.Tests` | xUnit tests, the API in memory (`BrokerageApiFactory`) | API |

## Properties open for brokers

Brokerage keeps its own copy of every property opened for brokers, so later tickets can check offers without calling the Property service (services talk through events, not HTTP).

- `PropertyOpenedForBrokersConsumer` (queue `brokerage-events`) → `OpenPropertyService.RecordAsync` → table `brokerage_open_properties`: `PropertyId` (key, the id from Property), `SellerId` (index), `Title` (≤ 120), `City` (≤ 100), `OpenedAt`.
- An event can arrive more than once, so a repeated event is ignored and only logged (`AddIfNewAsync`). Two copies at the same moment are caught by the primary key (unique violation → ignored).
- If saving fails, the message is tried again after 1, 5 and 15 s, then moved to `brokerage-events-error`.

## Broker offers (BR-2)

`Entities/BrokerOffer` (table `brokerage_broker_offers`, foreign key to `brokerage_open_properties`):

| Field | Rule |
|---|---|
| `PropertyId` | a property Brokerage knows as open for brokers, otherwise 404 |
| `Amount` | the price (EUR) the broker expects to get for the seller: > 0, ≤ 1,000,000,000, at most 2 decimals; `numeric(12,2)` |
| `Message` | to the seller, 10–2000 characters, trimmed |
| `ValidUntil` | in the future, at most 90 days ahead |
| `Status` | `Pending` → `Withdrawn` (broker), `Accepted` / `Rejected` (seller, BR-3), `Expired`. Stored as text |
| `BrokerName` | from the broker's token (`name`) when the offer is sent, so the seller sees who it is from |
| `CreatedAt`, `ClosedAt`, `BrokerId` | set by the service |

- **One active offer per broker and property.** Active = `Pending` and `ValidUntil` still in the future. A second one → 409. The service checks it, and a partial unique index (`PropertyId`, `BrokerId`) where `Status = 'Pending'` also stops two requests sent at the same moment (unique violation → 409).
- **Expiry needs no background job:** a pending offer past `ValidUntil` is shown as `Expired` (`StatusAt(now)`). When the broker sends a new offer for the same property, the old one is stored as `Expired` first, then the new one is added.
- After withdrawing, the broker may send a new offer. Other brokers can send their own offers for the same property at any time.
- Broken rules throw `BusinessRuleViolationException` with all errors by field (→ 400), also for `PropertyId`.
- `xmin` is the row version, so withdrawing and the seller's choice cannot overwrite each other (→ 409).
- Once the seller has chosen a broker, the property takes no new offers (→ 409).

## The seller chooses a broker (BR-3)

- The seller sees every offer for one of their properties: the accepted one first, then the active ones with the highest amount first, then the closed ones. Each offer shows the broker's name; the broker's conversion and rating come later (BR-5, Review).
- Accepting an offer (only an active one): the offer becomes `Accepted`, every other active offer for the property `Rejected` (a pending one past its date `Expired`), and the property (`OpenProperty`) remembers `ChosenOfferId`, `BrokerChosenAt` and the seller's email from the token (`SellerEmail`, for `BrokerContractSigned` in BR-4). All in one save.
- Only one choice per property: a second accept → 409. The property row has `xmin` as its row version too, so two accepts at the same moment cannot both pass (one → 409).
- Both checks (a broker already chosen, the offer still active) run before anything changes.

## Representation contract (BR-4)

- After the seller accepts an offer, its broker confirms it (`POST /contracts` with the offer id). That signs `RepresentationContract` (table `brokerage_contracts`): property, offer, seller and broker with their emails, `AgreedPrice` = the offer's amount, `SignedAt`.
- Only the broker of the accepted offer can confirm it (another broker's offer → 404, an offer that is not accepted → 409). One contract per property: a unique index on `PropertyId` (two confirmations at the same moment → 409) and on `OfferId`.
- The emails: the seller's comes from the seller's token when the offer was accepted (BR-3), the broker's from the broker's token now.
- After saving, Brokerage publishes `BrokerContractSigned` (`PropertyId`, `SellerId`, `SellerEmail`, `BrokerId`, `BrokerEmail`, `AgreedPrice`). Notification mails both parties; Property moves the property to Represented with the agreed price (PR-6). No outbox, as agreed in the team: if the queue is down the contract stays signed and the error is logged.
- Both parties see the contract (and each other's email); anyone else gets 404.

## Sale outcome and broker stats (BR-5)

- `SaleCompletedConsumer` and `SaleFailedConsumer` (queue `brokerage-events`) → `ContractService.RecordSaleAsync` / `RecordFailedSaleAsync` find the contract of the property and write the outcome on it:
  - `SaleCompleted`: `SaleId` and `SoldAt` (`RecordSale`). The same sale again changes nothing; another sale for a sold contract fails.
  - `SaleFailed`: `SaleFailedAt`, the first failed sale (`RecordFailedSale`). Again changes nothing; after the sale it fails. A later sale still counts.
  - A contract with another seller or broker, or no contract for the property, fails (`ContractNotFoundException`). After the retries the message waits in `brokerage-events-error`.
- The contract answers show `soldAt` and `saleFailedAt`.
- `GET /brokerage/brokers/{id}/stats` (`Controllers/BrokerStatsController`, `Services/Brokers/BrokerStatsService`, `Models/Brokers/BrokerStatsResponse`): `brokerId`, `contracts`, `sold` and `conversionPercent` = sold / contracts × 100 with one decimal, 0 without contracts. Calculated on each call, not stored. Every signed-in user can see it, so a seller can compare brokers.

## Endpoints

Through the gateway: `http://localhost:5000/broker-offers/...`, `/contracts/...` (the gateway forwards the path unchanged). The gateway also sends `/brokerage/...` here. Enums are text in JSON. Sample requests: `API/Brokerage.Api.http`.

| Method | Path | Who | What | Answers |
|---|---|---|---|---|
| `POST` | `/broker-offers` | Broker | new offer, body `{ propertyId, amount, message, validUntil }` | 201 + `Location`, 400, 404, 409 |
| `GET` | `/broker-offers/mine` | Broker | my offers, newest first, every status, with the property's title and city | 200 |
| `GET` | `/broker-offers/mine/{id}` | Broker (author) | one of mine | 200, 404 |
| `POST` | `/broker-offers/{id}/withdraw` | Broker (author) | take back an active offer | 200, 404, 409 |
| `GET` | `/broker-offers/property/{propertyId}` | Seller (owner) | `{ propertyId, propertyTitle, chosenOfferId, brokerChosenAt, offers: [...] }`; each offer with `brokerId`, `brokerName`, `amount`, `message`, `validUntil`, `status` | 200, 404 |
| `POST` | `/broker-offers/{id}/accept` | Seller (owner of the property) | accept the offer, reject the others; answers like the line above | 200, 404, 409 |
| `POST` | `/contracts` | Broker (of the accepted offer) | body `{ offerId }`: sign the contract, publish `BrokerContractSigned` | 201 + `Location`, 400, 404, 409 |
| `GET` | `/contracts/mine` | Seller or Broker | my contracts, newest first | 200 |
| `GET` | `/contracts/mine/{id}` | Seller or Broker (party) | one of my contracts | 200, 404 |
| `GET` | `/brokerage/brokers/{id}/stats` | any signed-in user | contracts, sales and conversion of the broker | 200, 401 |

- No token → 401, another role → 403.
- Another broker's offer, another seller's property or an offer for it, or a contract of others answers **404**, not 403, so nobody learns that it exists.
- Errors are ProblemDetails (`API/Errors/BrokerageExceptionHandler`): broken rules → 400 with `errors` by field, property not open / offer or contract not found → 404, second active offer, not active any more, a broker already chosen, or changed at the same moment → 409 (`detail` says why).

## Run

```bash
docker compose up -d postgres azurite        # in docker/
dotnet run --project services/Brokerage/API   # http://localhost:5003
```

- `GET /health`: `Healthy` when the service runs and reaches the database, otherwise `503 Unhealthy`. The gateway checks it every 10 s.
- API page (Development): `http://localhost:5003/api`.

## Settings

| Setting | Where | Value |
|---|---|---|
| `ConnectionStrings:MainDb` | `appsettings.Development.json`, Docker `ConnectionStrings__MainDb` | `main_db`; the service does not start without it |
| `Jwt:Key` | `appsettings.Development.json`, Docker `Jwt__Key` | the same key as Identity, at least 32 characters |
| `StorageQueue:ConnectionString` | `appsettings.Development.json` (local Azurite), Docker `StorageQueue__ConnectionString` | the event queues; required, the service does not start without it |

## Database

- `main_db`, every table starts with `brokerage_`; the migration history is in `__EFMigrationsHistory_Brokerage`, separate from Property and Sales.
- Migrations, from the repository root:

  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project services/Brokerage/Infrastructure --startup-project services/Brokerage/API --output-dir Data/Migrations
  dotnet ef database update      --project services/Brokerage/Infrastructure --startup-project services/Brokerage/API
  ```

## Tests

`dotnet test services/Brokerage/Tests` (89 tests): the sale outcome on the contract (`SaleOutcomeConsumerTests`: sold, failed, a repeated event, another sale, another seller or broker, failed after sold), the stats (`BrokerStatsApiTests`: counts and conversion, zeros, only this broker, every role, 401, the sale in the contract answer; `ContractTestFlow` signs a contract over HTTP), signing the contract (`RepresentationContractTests`), the contract endpoints and the event (`ContractsApiTests`: 201 with `BrokerContractSigned` and both emails, twice 409, not accepted 409, another broker 404, 400 without an offer, seller 403, queue down still signs, both parties see it and nobody else), the offer rules, expiry, withdrawing, accepting and choosing a broker (`BrokerOfferTests`), the seller's list and choice over HTTP (`SellerOffersApiTests`: order, accept and reject, a second choice 409, a withdrawn or expired offer 409, another seller 404, a broker 403, no offers after the choice), the offer endpoints over HTTP with real tokens (`BrokerOffersApiTests`: 401, 403, 201, 400 by field, 404, 409 for a second active offer, two brokers, a new offer after withdrawing or after expiry, another broker's offer 404), the open property (`OpenPropertyTests`), the event, a repeated event and a consumer for every event (`PropertyOpenedForBrokersConsumerTests`), the EF model (`DatabaseModelTests`: the migrations match the model, every table starts with `brokerage_`, its own migration history, the partial unique index for one pending offer, a new offer is inserted, the open property has a row version, one contract per property) and hosting (`HostingTests`: `/health`, a database that is down, 404 as ProblemDetails, no connection string). No database or queue is needed: `BrokerageApiFactory` swaps the repositories and the event publisher for fakes (`Tests/Fakes.cs`; the offer fake also refuses two pending offers like the index) and the clock, makes tokens with the test key (`TestTokens`, `CreateClientAs(userId, role)`), points the database and the queue to a closed port and leaves the database out of `/health`, except in the test that checks a database that is down.
