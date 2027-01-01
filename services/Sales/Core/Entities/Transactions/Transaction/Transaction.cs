using System.Text.Json.Serialization;
using Sales.Core.Exceptions;

namespace Sales.Core.Entities.Transactions;

/// <summary>Agreement between the broker and the buyer that the broker chose. Both must say "Yes".</summary>
public sealed class Transaction
{
    /// <summary>Creates a transaction that waits for both answers. Use <see cref="Auctions.Auction.ChooseBuyer"/>, which checks the rules.</summary>
    internal Transaction(
        Guid id,
        Guid auctionId,
        Guid propertyId,
        Guid brokerId,
        Guid buyerId,
        int amount,
        DateTimeOffset createdAt)
    {
        Id = id;
        AuctionId = auctionId;
        PropertyId = propertyId;
        BrokerId = brokerId;
        BuyerId = buyerId;
        Amount = amount;
        CreatedAt = createdAt;
    }

    /// <summary>Transaction id.</summary>
    public Guid Id { get; private set; }

    /// <summary>Auction that the buyer bid in.</summary>
    public Guid AuctionId { get; private set; }

    /// <summary>Property for sale.</summary>
    public Guid PropertyId { get; private set; }

    /// <summary>Broker who chose the buyer.</summary>
    public Guid BrokerId { get; private set; }

    /// <summary>Chosen buyer.</summary>
    public Guid BuyerId { get; private set; }

    /// <summary>Price in whole euros. The seller must never see it.</summary>
    public int Amount { get; private set; }

    /// <summary>Time when the broker chose the buyer (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Email of the broker. Null until the broker says "Yes".</summary>
    public string? BrokerEmail { get; private set; }

    /// <summary>Email of the buyer. Null until the buyer says "Yes".</summary>
    public string? BuyerEmail { get; private set; }

    /// <summary>Time when one side said "No" (UTC). Null until then.</summary>
    public DateTimeOffset? DeclinedAt { get; private set; }

    /// <summary>Time when the contacts were sent to both sides (UTC). Null until then.</summary>
    public DateTimeOffset? ContactsSentAt { get; private set; }

    /// <summary>Number of the last question about the sale that was sent. 0 when none was sent.</summary>
    public int FollowUpAttempt { get; private set; }

    /// <summary>Last answer of the broker about the sale. Null until the broker answers.</summary>
    public TransactionOutcome? BrokerOutcome { get; private set; }

    /// <summary>Last answer of the buyer about the sale. Null until the buyer answers.</summary>
    public TransactionOutcome? BuyerOutcome { get; private set; }

    /// <summary>State that follows from the answers.</summary>
    public TransactionStatus Status
    {
        get
        {
            if (DeclinedAt is not null)
            {
                return TransactionStatus.Declined;
            }

            if (BrokerEmail is null || BuyerEmail is null)
            {
                return TransactionStatus.WaitingForAnswers;
            }

            if (BrokerOutcome == TransactionOutcome.Failed || BuyerOutcome == TransactionOutcome.Failed)
            {
                return TransactionStatus.Failed;
            }

            return BrokerOutcome == TransactionOutcome.Sold && BuyerOutcome == TransactionOutcome.Sold
                ? TransactionStatus.Sold
                : TransactionStatus.Agreed;
        }
    }

    /// <summary>Saves the "Yes" of the broker or the buyer. A repeated "Yes" only saves the email again.</summary>
    public void Accept(Guid userId, string email)
    {
        if (Status == TransactionStatus.Declined)
        {
            throw new ConflictException("One side already said \"No\".");
        }

        if (userId == BrokerId)
        {
            BrokerEmail = email;
        }
        else
        {
            BuyerEmail = email;
        }
    }

    /// <summary>Saves the "No" of one side. Throws <see cref="ConflictException"/> after two "Yes" or one "No".</summary>
    public void Decline(DateTimeOffset now)
    {
        if (Status != TransactionStatus.WaitingForAnswers)
        {
            throw new ConflictException("The answer is already final.");
        }

        DeclinedAt = now;
    }

    /// <summary>Marks that both sides got the contact of the other.</summary>
    public void MarkContactsSent(DateTimeOffset now)
    {
        ContactsSentAt = now;
    }

    /// <summary>Marks that both sides got a question about the sale.</summary>
    public void MarkFollowUpSent(int attempt)
    {
        FollowUpAttempt = attempt;
    }

    /// <summary>Saves the answer of one side about the sale. Throws <see cref="ConflictException"/> when the result is final.</summary>
    public void RecordOutcome(Guid userId, TransactionOutcome outcome)
    {
        if (Status != TransactionStatus.Agreed)
        {
            throw new ConflictException("The sale is not waiting for a result.");
        }

        if (userId == BrokerId)
        {
            BrokerOutcome = outcome;
        }
        else
        {
            BuyerOutcome = outcome;
        }
    }
}

/// <summary>State of a transaction. JSON has the name, not the number.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TransactionStatus>))]
public enum TransactionStatus
{
    /// <summary>At least one answer is missing.</summary>
    WaitingForAnswers,

    /// <summary>Both sides said "Yes". The result of the sale is not known.</summary>
    Agreed,

    /// <summary>One side said "No".</summary>
    Declined,

    /// <summary>Both sides said that the property is sold.</summary>
    Sold,

    /// <summary>One side said that the sale failed.</summary>
    Failed,
}

/// <summary>Answer of one side about the sale. JSON has the name, not the number.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TransactionOutcome>))]
public enum TransactionOutcome
{
    /// <summary>The sale is not finished.</summary>
    InProgress,

    /// <summary>The property is sold.</summary>
    Sold,

    /// <summary>The sale failed.</summary>
    Failed,
}
