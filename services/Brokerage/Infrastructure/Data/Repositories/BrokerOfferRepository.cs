using Brokerage.Core.Entities;
using Brokerage.Core.Enums;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using Brokerage.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Brokerage.Infrastructure.Data.Repositories;

/// <summary>EF Core implementation of <see cref="IBrokerOfferRepository"/>.</summary>
internal sealed class BrokerOfferRepository(BrokerageDbContext database) : IBrokerOfferRepository
{
    public Task<BrokerOffer?> GetByIdAsync(Guid offerId, CancellationToken cancellationToken = default) =>
        database.BrokerOffers.FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken);

    public async Task<IReadOnlyList<BrokerOffer>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken = default) =>
        await database.BrokerOffers
            .Where(o => o.BrokerId == brokerId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BrokerOffer>> ListByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        await database.BrokerOffers.Where(o => o.PropertyId == propertyId).ToListAsync(cancellationToken);

    public Task<BrokerOffer?> FindPendingAsync(Guid propertyId, Guid brokerId, CancellationToken cancellationToken = default) =>
        database.BrokerOffers.FirstOrDefaultAsync(
            o => o.PropertyId == propertyId && o.BrokerId == brokerId && o.Status == BrokerOfferStatus.Pending,
            cancellationToken);

    public void Add(BrokerOffer offer) => database.BrokerOffers.Add(offer);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // xmin of the offer or the property changed between reading and saving: another request got there first.
            throw new BrokerOfferConcurrencyException(exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: BrokerOfferConfiguration.OnePendingOfferIndex,
        })
        {
            // Two offers from the same broker at the same moment: the other one was saved first.
            throw new BrokerOfferConflictException("You already have an active offer for this property.");
        }
    }
}
