# Property Service

Properties: data, images, base and selling price, statuses and search. The only service that changes a property's status.

Statuses: Draft → OpenForBrokers → Represented → Listed → Sold (a failed sale goes back from Listed to Represented).

## Projects

| Folder | Project | Contains | References |
|---|---|---|---|
| `Core/` | `Property.Core` | `Entities/`, `Enums/`, `Search/` (`PropertySearchCriteria`, `PropertySort`, `PagedResult`), `Interfaces/IPropertyRepository`, `Exceptions/`; no NuGet packages | nothing |
| `App/` | `Property.App` | `Services/` (`SellerPropertyService`, `PropertyImageService`, `PropertyQueryService`), `DTOs/` | Core, `shared/Contracts` |
| `Infrastructure/` | `Property.Infrastructure` | `Data/`: `PropertyDbContext`, `Configurations/`, `Migrations/`, `Repositories/PropertyRepository`, `AddPostgreSqlServices` | Core |
| `API/` | `Property.Api` | `Program.cs`, `Controllers/` (`SellerPropertiesController`, `PropertyImagesController`, `PropertiesController`, `PropertyBrokerController`, `PropertyCadastreController`), `Services/Properties/` (`PropertyBrokerService`, `PropertyCadastreService`), `Models/Properties/` (`PropertyBrokerResponse`, `PropertyCadastreCheckRequest`, `PropertyCadastreCheckResponse`), `Consumers/` (`BrokerContractSignedConsumer`, `AuctionOpenedConsumer`, `SaleCompletedConsumer`, `SaleFailedConsumer`), `Utilities/`, `Errors/PropertyExceptionHandler`, `Property.Api.http` (sample requests) | App, Infrastructure, `shared/Common` |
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
| `UpdateListing(details, now)` | Represented only; keeps `ExpectedPrice` | representing broker (PR-6) |
| `OpenForBrokers(now)` | Draft → OpenForBrokers | seller (PR-3) |
| `AssignBroker(brokerId, agreedPrice, now)` | OpenForBrokers → Represented | `BrokerContractSigned` (PR-6) |
| `MarkListed(now)` | Represented → Listed | `AuctionOpened` (PR-8) |
| `MarkSold(now)` | Listed → Sold | `SaleCompleted` (PR-8) |
| `ReturnToBroker(now)` | Listed → Represented | `SaleFailed` (PR-8) |

Table `property_properties`: enums as text, prices `numeric(12,2)`, area `numeric(9,2)`, rooms `numeric(3,1)`, indexes on `Status`, `City`, `SellerId`, `RepresentingBrokerId`, and PostgreSQL's `xmin` as the row version (two changes at once cannot overwrite each other).

### Images

`Entities/PropertyImage` (table `property_images`, foreign key to the property with cascade delete) describes each image; the file itself is in Azure Blob Storage (`IImageStorage`, private container `property-files`, key `{propertyId}/{imageId}.{jpg|png}`). Rules on `RealEstateProperty` (only while Draft or Represented; who may change them is `CanBeEditedBy`, below):

- `AddImage`: JPEG or PNG, larger than 0 and at most 5 MB, at most 10 per property; the first image is the cover; new images go at the end. The type comes from the file's first bytes (`ImageFileRules.DetectType`), never from its name or the browser's Content-Type, so a renamed `.exe` is rejected.
- `RemoveImage`: if it was the cover, the first remaining image becomes the cover.
- `SetCoverImage`: exactly one cover. `ReorderImages`: the list must name every image exactly once.
- Adding an image also changes `UpdatedAt`, so the property's `xmin` stops two uploads at once from passing the limit together.
- `CanBeEditedBy(userId)` (PR-6): the seller while Draft, the representing broker while Represented, nobody else and in no other status. Before the contract the seller prepares the listing; after it the broker runs it and the seller only sees it (409 when they try).
- `CanBeViewedBy(userId, isBroker)`: a draft only its seller; OpenForBrokers also every broker (they need it to make an offer); from Represented on everyone. PR-5 uses the same rule for the public list.
- Ids are made in code, so the EF configuration says `ValueGeneratedNever()`; without it EF sends an UPDATE for a new image and the save fails (`DatabaseModelTests` checks it).

## The broker takes over (PR-6)

- `API/Consumers/BrokerContractSignedConsumer` (queue `property-events`) → `PropertyBrokerService.AssignBrokerAsync` → `AssignBroker(brokerId, agreedPrice)`: OpenForBrokers → Represented, `RepresentingBrokerId`, `AgreedPrice` (shown everywhere as the price), `RepresentedAt`. The property is then in the public list.
- A repeated event (already represented by that broker) is ignored. An unknown property, another seller in the event or a status other than OpenForBrokers throws: after the retries (1, 5, 15 s) the message waits in `property-events-error`.
- From then on the broker changes the details (`UpdateListing`) and the images; the seller sees the property in `mine` but changing it answers 409. The seller's `ExpectedPrice` stays as it was and the broker never sees it (`PropertyBrokerResponse` has no `expectedPrice` and no `sellerId`).
- An event published before this consumer existed (no queue yet) is lost: no outbox, as agreed in the team.

## Auction and sale (PR-8)

Sales tells Property how the sale goes. Each consumer calls one method of `PropertyBrokerService`, in the queue `property-events`:

| Event | Method | Status | A repeated event | Fails (then `property-events-error`) |
|---|---|---|---|---|
| `AuctionOpened` | `MarkListedAsync` | Represented → Listed, `ListedAt` | already Listed: nothing | unknown property, a status other than Represented |
| `SaleCompleted` | `MarkSoldAsync` | Listed → Sold, `SoldAt` | already Sold: nothing | unknown property, another seller or broker, a status other than Listed |
| `SaleFailed` | `ReturnToBrokerAsync` | Listed → Represented | already Represented: nothing | unknown property, another broker, a status other than Listed |

- While Listed nobody changes the listing (409). After a failed sale the broker changes it again and can open a new auction.
- `AuctionOpened` has no broker id, so Property cannot check who opened the auction; Sales allows it only to the representing broker.

## Cadastre check (PR-7)

The representing broker checks the property in the cadastre and writes down what they found. Only while Represented, like the listing.

- `Core/Entities/CadastreCheck` (table `property_cadastre_checks`, one row per property, owned by the property and loaded with it): `OwnerName` (≤ 200), `Encumbrances` (mortgages and similar, empty when none), `IsRegisteredInCadastre` (what the broker found, next to the seller's own `IsRegistered`), `Note`, `OwnerMatchesSeller`, `PowerOfAttorneyNote`, the power of attorney file (`PowerOfAttorneyFileType`, `PowerOfAttorneySizeBytes`, `PowerOfAttorneyAddedAt`) and `CheckedAt`. The rules are in `CadastreCheckDetails.Validate` and on `RealEstateProperty` (`RecordCadastreCheck`, `AttachPowerOfAttorney`).
- **The owner and the seller:** Property does not know the seller's name, and names are hard to compare (č and ć, order, middle names). So the broker compares them and sets `OwnerMatchesSeller`. When it is false, `PowerOfAttorneyNote` is required (which power of attorney, from whom).
- **The badge "Cadastre checked"** (`IsCadastreVerified`, `cadastreVerified` in every answer): the check is recorded and the owner is the seller, or the power of attorney file is there.
- **The power of attorney file:** PDF, JPEG or PNG, at most 5 MB, the type read from the first bytes (`DocumentFileRules`). It is kept in the same file storage as the images, key `{propertyId}/power-of-attorney.{pdf|jpg|png}`. A new file replaces the old one. When the broker corrects the check to "the owner is the seller", the file is deleted.
- **Who sees what:** the seller and the representing broker see the check and open the file; another user gets 404. Public answers have only `cadastreVerified`, never the owner, the encumbrances or the power of attorney (a test checks it).
- `API/Controllers/PropertyCadastreController`, `API/Services/Properties/PropertyCadastreService`, `API/Models/Properties/PropertyCadastreCheckRequest` and `PropertyCadastreCheckResponse`.

## Endpoints

Through the gateway: `http://localhost:5000/properties/...` (the gateway forwards the path unchanged). Enums are text in JSON (`"type": "Apartment"`). Sample requests: `API/Property.Api.http`.

| Method | Path | Who | What | Answers |
|---|---|---|---|---|
| `POST` | `/properties` | Seller | new property in Draft (body: the fields above) | 201 + `Location`, 400 |
| `GET` | `/properties/mine` | Seller | my properties, newest first, every status | 200 |
| `GET` | `/properties/mine/{id}` | Seller (owner) | one of mine, with address and expected price | 200, 404 |
| `PUT` | `/properties/{id}` | Seller (owner) | replace the details, only while Draft | 200, 400, 404, 409 |
| `DELETE` | `/properties/{id}` | Seller (owner) | delete, only while Draft | 204, 404, 409 |
| `POST` | `/properties/{id}/open-for-brokers` | Seller (owner) | Draft → OpenForBrokers, then publishes `PropertyOpenedForBrokers` (`PropertyId`, `SellerId`, `Title`, `City`) | 200, 404, 409 |
| `GET` | `/properties` | everyone, no token | the public list: Represented, Listed and Sold, 20 per page, filters and sort below | 200, 400 |
| `GET` | `/properties/{id}` | see `CanBeViewedBy`; no token needed once public | one property with its gallery, `price` and `brokerId` | 200, 404 |
| `GET` | `/properties/open-for-brokers` | Broker | properties open for offers, same filters (no price yet) | 200, 400, 401, 403 |
| `GET` | `/properties/represented` | Broker | the properties I represent, newest contract first, with the address and `agreedPrice`, `canEdit` | 200 |
| `GET` | `/properties/represented/{id}` | Broker (representing) | one of them | 200, 404 |
| `PUT` | `/properties/{id}/listing` | Broker (representing) | replace the details (same body as the seller's; `expectedPrice` is ignored), only while Represented | 200, 400, 404, 409 |
| `GET` | `/properties/{id}/cadastre` | Seller (owner) or Broker (representing) | the cadastre check | 200, 404 (also before the broker checks) |
| `PUT` | `/properties/{id}/cadastre` | Broker (representing) | record or correct the check: `ownerName`, `encumbrances`, `isRegisteredInCadastre`, `note`, `ownerMatchesSeller`, `powerOfAttorneyNote`; only while Represented | 200, 400, 404, 409 |
| `PUT` | `/properties/{id}/cadastre/power-of-attorney` | Broker (representing) | upload the power of attorney: multipart form, field `file`; only when the owner is not the seller | 200, 400, 404, 409, 413 |
| `GET` | `/properties/{id}/cadastre/power-of-attorney` | Seller (owner) or Broker (representing) | the file, with its type and `X-Content-Type-Options: nosniff` | 200, 404 |
| `POST` | `/properties/{id}/images` | Seller (owner) while Draft, Broker (representing) while Represented | upload one image: multipart form, field `file` | 201 + `Location`, 400, 404, 409, 413 |
| `GET` | `/properties/{id}/images/{imageId}` | see `CanBeViewedBy`; no token needed once public | the file, with its type and `X-Content-Type-Options: nosniff` | 200, 404 |
| `DELETE` | `/properties/{id}/images/{imageId}` | as upload | delete an image and its file | 204, 404, 409 |
| `POST` | `/properties/{id}/images/{imageId}/cover` | as upload | make it the cover; returns the gallery | 200, 404, 409 |
| `PUT` | `/properties/{id}/images/order` | as upload | body `{ "imageIds": [...] }`, every image once; returns the gallery | 200, 400, 404, 409 |

- No token → 401, another role → 403 (ProblemDetails from `shared/Common`).
- Another seller's property, or a property another broker represents, answers **404**, not 403, so nobody learns that it exists. The seller of a represented property, or the broker while it is Listed, gets **409**.
- **Public answers** (`PropertyCardResponse` in lists, `PublicPropertyResponse` for the detail) never have the seller's id or name, the exact address or the expected price; `price` is `AgreedPrice`. `PublicPropertiesApiTests.NoPublicAnswer_RevealsTheSellerTheAddressOrTheExpectedPrice` checks every public answer by field name and by value.
- **Filters** (query string, all optional): `city`, `municipality` (exact, case ignored, also `vračar` = `Vračar`), `type`, `minPrice`, `maxPrice` (only properties with a price match), `minAreaM2`, `maxAreaM2`, `minRooms`, `maxRooms`, `sort` (`Newest` default, `PriceLowToHigh`, `PriceHighToLow` with no price last, `LargestArea`), `page` (from 1). Wrong values → 400 by field. The answer: `{ items, page, pageSize: 20, totalCount, totalPages }`; a card has `price`, `coverImageUrl` and `imageCount`.
- The filter and order are written once, in `Core/Search/PropertySearchCriteria` (`ToFilter`, `ApplyOrder`), and used by both the database and the test repository; `DatabaseModelTests.SearchQuery_IsTranslatedToSql` checks that EF Core turns them into SQL.
- `SellerPropertyResponse` has `images` (id, `url`, `sortOrder`, `isCover`, `contentType`, `sizeBytes`). `url` is relative to the API base (`/properties/{id}/images/{imageId}`); the frontend puts the gateway address in front. Deleting a property deletes its image files too.
- An image of a property the user may not see answers 404, like one that does not exist. The frontend loads images of a draft with the token (HttpClient as a blob), because an `<img src>` cannot send it.
- Errors are ProblemDetails (`API/Errors/PropertyExceptionHandler`): broken rules → 400 with `errors` by field (`Title`, `Rooms`, ...), not found → 404, wrong status → 409 (`detail` says why), changed by someone else at the same moment (`xmin`) → 409.
- The event is published after saving. If the queue is down the property still opens and the error is logged (no outbox).

## Run

```bash
docker compose up -d postgres azurite    # in docker/
dotnet run --project services/Property/API   # http://localhost:5002
```

- `GET /health`: `Healthy` when the service runs and reaches the database, otherwise `503 Unhealthy`. The gateway checks it every 10 s.
- API page (Development): `http://localhost:5002/api`.

## Settings

| Setting | Where | Value |
|---|---|---|
| `ConnectionStrings:MainDb` | `appsettings.Development.json`, Docker `ConnectionStrings__MainDb` | `main_db`; the service does not start without it |
| `Jwt:Key` | `appsettings.Development.json`, Docker `Jwt__Key` | the same key as Identity, at least 32 characters |
| `StorageQueue:ConnectionString` | `appsettings.Development.json` (local Azurite), Docker `StorageQueue__ConnectionString` | the event queues; required, the service does not start without it |
| `BlobStorage:ConnectionString` | `appsettings.Development.json` (local Azurite), Docker `BlobStorage__ConnectionString` | the uploaded files; required, the service does not start without it |

## Database

- `main_db`, every table starts with `property_`; the migration history is in `__EFMigrationsHistory_Property`, separate from Brokerage and Sales.
- Migrations, from the repository root:

  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project services/Property/Infrastructure --startup-project services/Property/API --output-dir Data/Migrations
  dotnet ef database update      --project services/Property/Infrastructure --startup-project services/Property/API
  ```

## Tests

`dotnet test services/Property/Tests` (224 tests): the cadastre check (`CadastreCheckTests`: the rules, the badge, the power of attorney, who and when; `PropertyCadastreApiTests`: recording, 400 by field, 404 for others, 403 for the seller and a buyer, 409 while Listed, the PDF upload and download, a renamed `.exe`, replacing and deleting the file, the public answers with only the badge), the auction and sale events (`SaleEventsConsumerTests`: each status change, a repeated event, unknown property, another seller or broker, a wrong status, a new auction after a failed sale), the broker's part (`BrokerListingTests`: who may edit in which status, the expected price kept; `BrokerContractSignedConsumerTests`: the event, a repeated event, unknown property, another seller, a draft, a consumer for every event; `BrokerPropertiesApiTests`: the broker's list without the seller's private fields, editing, 409 while Listed, 404 for another broker, the seller 409 after the contract, the broker's images), the field rules (`PropertyDetailsTests`), the search filter, order and paging (`PropertySearchCriteriaTests`), the public list, detail, brokers' list, visibility by status and anonymity (`PublicPropertiesApiTests`), the image rules (`PropertyImageRulesTests`), uploading, deleting and serving images (`PropertyImageServiceTests`, `PropertyImagesApiTests` with a real multipart upload), creating, editing and the order of the statuses (`RealEstatePropertyTests`), the seller's actions with a fake repository and publisher (`SellerPropertyServiceTests`), the endpoints over HTTP with real tokens (`SellerPropertiesApiTests`: 401, 403, 201, 400 by field, 404 for another seller, 409 after publishing, the event), the EF model (`DatabaseModelTests`: the migrations match the model, every table starts with `property_`, enums are text, a new image is inserted and not updated, the search query translates to SQL) and hosting (`HostingTests`). No database or queue is needed: `PropertyApiFactory` swaps the repository and the event publisher for fakes (`Tests/Fakes.cs`, also `FakeImageStorage` for the files and `TestImages` for JPEG, PNG and a renamed `.exe`), makes tokens with the test key (`TestTokens`), points the database and the queue to a closed port and leaves the database out of `/health`, except in the test that checks a database that is down.
