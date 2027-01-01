namespace Sales.Core.Entities.Transactions;

/// <summary>Transaction storage.</summary>
public interface ITransactionRepository : IRepository<Transaction>
{
    /// <summary>Returns the newest transaction of an auction, or null when no buyer was chosen.</summary>
    Task<Transaction?> GetNewestAsync(Guid auctionId, CancellationToken cancellationToken = default);

    /// <summary>Returns the transactions of a broker or a buyer, the newest first.</summary>
    Task<List<Transaction>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Returns the agreed transactions whose contacts are not sent.</summary>
    Task<List<Transaction>> GetWithoutContactsAsync(CancellationToken cancellationToken = default);
}
