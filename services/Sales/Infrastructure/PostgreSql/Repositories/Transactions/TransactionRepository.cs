using Microsoft.EntityFrameworkCore;
using Sales.Core.Entities.Transactions;

namespace Sales.Infrastructure.PostgreSql.Repositories.Transactions;

/// <summary><see cref="ITransactionRepository"/> over EF Core and PostgreSQL.</summary>
public sealed class TransactionRepository(SalesDbContext salesDbContext)
    : Repository<Transaction>(salesDbContext), ITransactionRepository
{
    /// <inheritdoc />
    protected override string DuplicateMessage => "The auction already has a chosen buyer.";

    /// <inheritdoc />
    protected override string ConcurrentChangeMessage => "The other side answered at the same time. Try again.";

    /// <inheritdoc />
    public async Task<Transaction?> GetNewestAsync(Guid auctionId, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Transactions
            .Where(transaction => transaction.AuctionId == auctionId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Transaction>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Transactions
            .Where(transaction => transaction.BrokerId == userId || transaction.BuyerId == userId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Transaction>> GetWithoutContactsAsync(CancellationToken cancellationToken = default)
    {
        return await SalesDbContext.Transactions
            .Where(transaction => transaction.BrokerEmail != null
                && transaction.BuyerEmail != null
                && transaction.DeclinedAt == null
                && transaction.ContactsSentAt == null)
            .ToListAsync(cancellationToken);
    }
}
