using Sales.Core.Entities.Transactions;

namespace Sales.Api.Models.Transactions;

/// <summary>Transaction for its broker and its buyer. The seller must never get it, because it has the price.</summary>
public sealed class TransactionResponse
{
    /// <summary>Transaction id.</summary>
    public required Guid Id { get; init; }

    /// <summary>Auction that the buyer bid in.</summary>
    public required Guid AuctionId { get; init; }

    /// <summary>Property for sale.</summary>
    public required Guid PropertyId { get; init; }

    /// <summary>Broker who chose the buyer.</summary>
    public required Guid BrokerId { get; init; }

    /// <summary>Chosen buyer.</summary>
    public required Guid BuyerId { get; init; }

    /// <summary>Price in whole euros.</summary>
    public required int Amount { get; init; }

    /// <summary>Time when the broker chose the buyer (UTC).</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>State that follows from the answers.</summary>
    public required TransactionStatus Status { get; init; }

    /// <summary>True when the broker said "Yes".</summary>
    public required bool BrokerAccepted { get; init; }

    /// <summary>True when the buyer said "Yes".</summary>
    public required bool BuyerAccepted { get; init; }

    /// <summary>Last answer of the broker about the sale. Null until the broker answers.</summary>
    public required TransactionOutcome? BrokerOutcome { get; init; }

    /// <summary>Last answer of the buyer about the sale. Null until the buyer answers.</summary>
    public required TransactionOutcome? BuyerOutcome { get; init; }

    /// <summary>Creates the response from a transaction.</summary>
    public static TransactionResponse FromTransaction(Transaction transaction)
    {
        return new TransactionResponse
        {
            Id = transaction.Id,
            AuctionId = transaction.AuctionId,
            PropertyId = transaction.PropertyId,
            BrokerId = transaction.BrokerId,
            BuyerId = transaction.BuyerId,
            Amount = transaction.Amount,
            CreatedAt = transaction.CreatedAt,
            Status = transaction.Status,
            BrokerAccepted = transaction.BrokerEmail is not null,
            BuyerAccepted = transaction.BuyerEmail is not null,
            BrokerOutcome = transaction.BrokerOutcome,
            BuyerOutcome = transaction.BuyerOutcome,
        };
    }
}
