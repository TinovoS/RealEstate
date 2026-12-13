# RealEstate.Contracts

The events that services send each other over RabbitMQ. An event is a short record of something that already happened ("the contract was signed"); the sender publishes it and goes on, and every service that cares gets its own copy from its own queue. No NuGet packages, so any layer may reference it.

## Events

| Event | Published by | Listened to by | Fields |
|---|---|---|---|
| `PropertyOpenedForBrokers` | Property | (none yet) | `PropertyId`, `SellerId`, `Title`, `City` |
| `BrokerContractSigned` | Brokerage | Notification (mail to seller and broker) | `PropertyId`, `SellerId`, `SellerEmail`, `BrokerId`, `BrokerEmail`, `AgreedPrice` |
| `AuctionOpened` | Sales | (none yet) | `PropertyId`, `AuctionId`, `EndsAt` |
| `AuctionClosed` | Sales | Notification (mail to broker) | `AuctionId`, `PropertyId`, `BrokerEmail`, `BidCount` |
| `ContactExchanged` | Sales | Notification (mail to broker and buyer) | `PropertyId`, `BrokerId`, `BrokerEmail`, `BuyerId`, `BuyerEmail` |
| `SaleFollowUpDue` | Sales | Notification (mail to broker and buyer) | `SaleId`, `BrokerEmail`, `BuyerEmail`, `Attempt` (1 = after 7 days, 2 = after 30 days) |
| `SaleCompleted` | Sales | (none yet; Property can mark the property sold, Review can allow a review) | `SaleId`, `PropertyId`, `SellerId`, `BrokerId`, `BuyerId` |
| `SaleFailed` | Sales | (none yet; Property can offer the property again) | `PropertyId`, `BrokerId` |
| `EmailVerificationRequested` | Identity | Notification (mail with the code) | `UserId`, `Email`, `Code` |

The publishers and the "none yet" listeners are a plan: each service owner wires their own side. Events that lead to an email carry the addresses, so Notification never has to ask another service for them.

## Rules for changing an event

- Events are `sealed record`s with `required` properties, in `RealEstate.Contracts.Events`. The namespace and class name are the RabbitMQ exchange name (`RealEstate.Contracts.Events:ContactExchanged`), so do not rename or move them.
- Adding a property is safe if listeners can live without it. Removing or renaming one breaks the listeners: agree with their owners first, or add a new event.
- Only data, no logic and no references to a service's own classes.

## Publish an event

In the service, register the bus once (see `shared/Common/README.md`, "Messaging") and use `IEventPublisher` from the App layer. It is a plain interface, so App needs only this project, not MassTransit.

```csharp
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

public sealed class ContractService(IContractRepository contracts, IEventPublisher events) : IContractService
{
    public async Task SignAsync(..., CancellationToken cancellationToken)
    {
        ...
        await contracts.SaveAsync(contract, cancellationToken);   // first save
        await events.PublishAsync(new BrokerContractSigned        // then publish
        {
            PropertyId = contract.PropertyId,
            ...
        }, cancellationToken);
    }
}
```

Publish **after** the change is saved. There is no outbox: if RabbitMQ is down right then, the publish fails and the change stays saved, so handle that the same way as any failed outside call (log it; do not undo the business change for an email).

In tests, replace `IEventPublisher` with a fake that keeps the events in a list.
