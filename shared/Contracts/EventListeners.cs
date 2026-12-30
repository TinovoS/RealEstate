using RealEstate.Contracts.Events;

namespace RealEstate.Contracts;

/// <summary>The services that receive each event. The publisher puts one copy in the queue of each service.</summary>
public static class EventListeners
{
    /// <summary>Service names by event type. An empty list means that no service listens yet.</summary>
    public static readonly IReadOnlyDictionary<Type, IReadOnlyList<string>> ByEvent = new Dictionary<Type, IReadOnlyList<string>>
    {
        [typeof(PropertyOpenedForBrokers)] = ["brokerage"],
        [typeof(BrokerContractSigned)] = ["notification", "property", "sales"],
        [typeof(AuctionOpened)] = ["property"],
        [typeof(AuctionClosed)] = ["notification"],
        [typeof(ContactExchanged)] = ["notification"],
        [typeof(SaleFollowUpDue)] = ["notification"],
        [typeof(SaleCompleted)] = ["property", "brokerage"],
        [typeof(SaleFailed)] = ["property", "brokerage"],
        [typeof(EmailVerificationRequested)] = ["notification"],
    };
}
