using Microsoft.Extensions.Options;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;
using Sales.Api.Services.Auctions;
using Sales.Core.Entities.Auctions;
using Sales.Core.Entities.Transactions;
using Sales.Core.Exceptions;

namespace Sales.Api.Services.Transactions;

/// <summary>Agreement between the broker and the chosen buyer.</summary>
public sealed partial class TransactionService(
    ITransactionRepository transactionRepository,
    IAuctionBidRepository auctionBidRepository,
    IAuctionPropertyRepository auctionPropertyRepository,
    AuctionService auctionService,
    IEventPublisher eventPublisher,
    IOptions<SalesOptions> salesOptions,
    TimeProvider timeProvider,
    ILogger<TransactionService> logger)
{
    /// <summary>Chooses the buyer of a bid. It does not have to be the highest bid.</summary>
    public async Task<Transaction> ChooseBuyerAsync(
        Guid brokerId,
        Guid bidId,
        CancellationToken cancellationToken = default)
    {
        var bid = await auctionBidRepository.GetByIdAsync(bidId, cancellationToken)
            ?? throw new NotFoundException("Bid does not exist.");
        var auction = await auctionService.GetByBrokerAsync(brokerId, bid.AuctionId, cancellationToken);

        var transaction = auction.ChooseBuyer(brokerId, bid, timeProvider.GetUtcNow());
        await transactionRepository.AddAsync(transaction, cancellationToken);

        LogBuyerChosen(logger, transaction.Id, auction.Id, bid.BuyerId);

        return transaction;
    }

    /// <summary>Gets the transactions of a broker or a buyer, the newest first.</summary>
    public async Task<List<Transaction>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await transactionRepository.GetByUserAsync(userId, cancellationToken);
    }

    /// <summary>Gets only the status for the seller, because the seller must not see the price.</summary>
    public async Task<TransactionStatus> GetStatusForSellerAsync(
        Guid sellerId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var auctionProperty = await auctionPropertyRepository.GetByIdAsync(propertyId, cancellationToken);

        if (auctionProperty?.SellerId != sellerId)
        {
            throw new NotFoundException("Property does not exist.");
        }

        var auction = await auctionService.GetNewestAsync(propertyId, cancellationToken);
        var transaction = await transactionRepository.GetNewestAsync(auction.Id, cancellationToken)
            ?? throw new NotFoundException("The broker has not chosen a buyer.");

        return transaction.Status;
    }

    /// <summary>Saves the "Yes" of the broker or the buyer, with the email that the other side gets.</summary>
    public async Task<Transaction> AcceptAsync(
        Guid userId,
        string email,
        Guid transactionId,
        CancellationToken cancellationToken = default)
    {
        var transaction = await GetForUserAsync(userId, transactionId, cancellationToken);

        transaction.Accept(userId, email);
        await transactionRepository.UpdateAsync(transaction, cancellationToken);

        LogAccepted(logger, transactionId, userId);

        return transaction;
    }

    /// <summary>Saves the "No" of the broker or the buyer. The broker can then choose again.</summary>
    public async Task<Transaction> DeclineAsync(
        Guid userId,
        Guid transactionId,
        CancellationToken cancellationToken = default)
    {
        var transaction = await GetForUserAsync(userId, transactionId, cancellationToken);

        transaction.Decline(timeProvider.GetUtcNow());
        await transactionRepository.UpdateAsync(transaction, cancellationToken);

        LogDeclined(logger, transactionId, userId);

        return transaction;
    }

    /// <summary>Saves the answer of the broker or the buyer about the sale. "Sold" counts only when both say it.</summary>
    public async Task<Transaction> RecordOutcomeAsync(
        Guid userId,
        Guid transactionId,
        TransactionOutcome outcome,
        CancellationToken cancellationToken = default)
    {
        var transaction = await GetForUserAsync(userId, transactionId, cancellationToken);

        transaction.RecordOutcome(userId, outcome);
        await transactionRepository.UpdateAsync(transaction, cancellationToken);

        LogOutcomeRecorded(logger, transactionId, userId, outcome);

        return transaction;
    }

    /// <summary>Sends the contacts after two "Yes". When an event is not sent, the transaction stays for the next call.</summary>
    public async Task SendContactsAsync(CancellationToken cancellationToken = default)
    {
        foreach (var transaction in await transactionRepository.GetWithoutContactsAsync(cancellationToken))
        {
            await eventPublisher.PublishAsync(
                new ContactExchanged
                {
                    PropertyId = transaction.PropertyId,
                    BrokerId = transaction.BrokerId,
                    BrokerEmail = transaction.BrokerEmail!,
                    BuyerId = transaction.BuyerId,
                    BuyerEmail = transaction.BuyerEmail!,
                },
                cancellationToken);

            transaction.MarkContactsSent(timeProvider.GetUtcNow());
            await transactionRepository.UpdateAsync(transaction, cancellationToken);

            LogContactsSent(logger, transaction.Id);
        }
    }

    /// <summary>Asks both sides about the sale, at most two times. When an event is not sent, the next call asks again.</summary>
    public async Task SendFollowUpsAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var firstDueTime = now - salesOptions.Value.FirstFollowUpAfter;
        var secondDueTime = now - salesOptions.Value.SecondFollowUpAfter;

        foreach (var transaction in await transactionRepository.GetWithDueFollowUpAsync(
            firstDueTime,
            secondDueTime,
            cancellationToken))
        {
            var attempt = transaction.ContactsSentAt <= secondDueTime ? 2 : 1;

            await eventPublisher.PublishAsync(
                new SaleFollowUpDue
                {
                    SaleId = transaction.Id,
                    BrokerEmail = transaction.BrokerEmail!,
                    BuyerEmail = transaction.BuyerEmail!,
                    Attempt = attempt,
                },
                cancellationToken);

            transaction.MarkFollowUpSent(attempt);
            await transactionRepository.UpdateAsync(transaction, cancellationToken);

            LogFollowUpSent(logger, transaction.Id, attempt);
        }
    }

    /// <summary>Tells the other services about finished sales.</summary>
    public async Task SendResultsAsync(CancellationToken cancellationToken = default)
    {
        foreach (var transaction in await transactionRepository.GetWithUnsentResultAsync(cancellationToken))
        {
            await auctionService.SendResultAsync(transaction, cancellationToken);
        }
    }

    private async Task<Transaction> GetForUserAsync(
        Guid userId,
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var transaction = await transactionRepository.GetByIdAsync(transactionId, cancellationToken);

        if (transaction is null || (transaction.BrokerId != userId && transaction.BuyerId != userId))
        {
            throw new NotFoundException("Transaction does not exist.");
        }

        return transaction;
    }

    [LoggerMessage(LogLevel.Information, "Transaction {TransactionId} created in auction {AuctionId} for buyer {BuyerId}")]
    private static partial void LogBuyerChosen(ILogger logger, Guid transactionId, Guid auctionId, Guid buyerId);

    [LoggerMessage(LogLevel.Information, "Transaction {TransactionId} accepted by user {UserId}")]
    private static partial void LogAccepted(ILogger logger, Guid transactionId, Guid userId);

    [LoggerMessage(LogLevel.Information, "Transaction {TransactionId} declined by user {UserId}")]
    private static partial void LogDeclined(ILogger logger, Guid transactionId, Guid userId);

    [LoggerMessage(LogLevel.Information, "Contacts of transaction {TransactionId} sent")]
    private static partial void LogContactsSent(ILogger logger, Guid transactionId);

    [LoggerMessage(LogLevel.Information, "Transaction {TransactionId} got the outcome {Outcome} from user {UserId}")]
    private static partial void LogOutcomeRecorded(
        ILogger logger,
        Guid transactionId,
        Guid userId,
        TransactionOutcome outcome);

    [LoggerMessage(LogLevel.Information, "Question {Attempt} about transaction {TransactionId} sent")]
    private static partial void LogFollowUpSent(ILogger logger, Guid transactionId, int attempt);
}
