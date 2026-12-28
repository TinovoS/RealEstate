# RealEstate.Contracts

The events that services send each other over Azure Storage queues. An event is a short record of something that already happened ("the contract was signed"); the sender publishes it and goes on, and every service that cares gets its own copy from its own queue. No NuGet packages.

## Events

| Event | Published by | Listened to by | Fields |
|---|---|---|---|
| `PropertyOpenedForBrokers` | Property | Brokerage | `PropertyId`, `SellerId`, `Title`, `City` |
| `BrokerContractSigned` | Brokerage | Notification (mail to seller and broker), Property (the broker takes over), Sales (the broker can open an auction) | `PropertyId`, `SellerId`, `SellerEmail`, `BrokerId`, `BrokerEmail`, `AgreedPrice` |
| `AuctionOpened` | Sales | Property (the property becomes Listed) | `PropertyId`, `AuctionId`, `EndsAt` |
| `AuctionClosed` | Sales | Notification (mail to broker) | `AuctionId`, `PropertyId`, `BrokerEmail`, `BidCount` |
| `ContactExchanged` | Sales | Notification (mail to broker and buyer) | `PropertyId`, `BrokerId`, `BrokerEmail`, `BuyerId`, `BuyerEmail` |
| `SaleFollowUpDue` | Sales | Notification (mail to broker and buyer) | `SaleId`, `BrokerEmail`, `BuyerEmail`, `Attempt` (1 = after 7 days, 2 = after 30 days) |
| `SaleCompleted` | Sales | Property (the property becomes Sold), Brokerage (the sale counts for the broker's conversion); Review can allow a review | `SaleId`, `PropertyId`, `SellerId`, `BrokerId`, `BuyerId` |
| `SaleFailed` | Sales | Property (back to Represented, the broker can open a new auction), Brokerage (recorded on the contract) | `PropertyId`, `BrokerId` |
| `EmailVerificationRequested` | Identity | Notification (mail with the code) | `UserId`, `Email`, `Code` |

The publishers and the "none yet" listeners are a plan: each service owner wires their own side. Events that lead to an email carry the addresses, so Notification never has to ask another service for them.

## Who receives an event

A storage queue gives each message to one reader. The publisher therefore puts one copy in the queue of each service that listens. `EventListeners.cs` has the list, and it must match the table above.

To listen to an event, add your service name to `EventListeners.cs`. Without it, the service does not start.

## Rules for changing an event

- Events are `sealed record`s with `required` properties, in `RealEstate.Contracts.Events`. The class name is in each message, so do not rename an event.
- Adding a property is safe if listeners can live without it. Removing or renaming one breaks the listeners: agree with their owners first, or add a new event.
- Only data, no logic and no references to a service's own classes.

## Publish an event

Call `AddRealEstateEvents` once in `Program.cs` (see `shared/Common/README.md`, "Events"). Then use `IEventPublisher` in a service class in `API/Services/`. The API project gets this project through `shared/Common`.

```csharp
using RealEstate.Contracts;
using RealEstate.Contracts.Events;
using Sales.Core.Entities.Auctions;

namespace Sales.Api.Services.Auctions;

/// <summary>Auction rules.</summary>
public sealed partial class AuctionService(
    IAuctionRepository auctionRepository,
    IEventPublisher eventPublisher,
    ILogger<AuctionService> logger)
{
    /// <summary>Saves the auction, then tells the other services.</summary>
    public async Task OpenAsync(Auction auction, CancellationToken cancellationToken = default)
    {
        await auctionRepository.AddAsync(auction, cancellationToken);

        try
        {
            await eventPublisher.PublishAsync(
                new AuctionOpened
                {
                    PropertyId = auction.PropertyId,
                    AuctionId = auction.Id,
                    EndsAt = auction.EndsAt,
                },
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogAuctionOpenedNotPublished(logger, exception, auction.Id);
        }
    }

    [LoggerMessage(LogLevel.Error, "Auction {AuctionId} is open, but AuctionOpened was not published")]
    private static partial void LogAuctionOpenedNotPublished(ILogger logger, Exception exception, Guid auctionId);
}
```

Publish **after** the change is saved. There is no outbox: if the queue is down right then, the publish fails and the change stays saved, so handle that the same way as any failed outside call (log it; do not undo the business change for an email).

In tests, replace `IEventPublisher` with a fake that keeps the events in a list.
