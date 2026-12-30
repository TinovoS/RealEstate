using Brokerage.Core.Entities;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using Brokerage.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Brokerage.Infrastructure.Data.Repositories;

/// <summary>EF Core implementation of <see cref="IContractRepository"/>.</summary>
internal sealed class ContractRepository(BrokerageDbContext database) : IContractRepository
{
    public Task<RepresentationContract?> GetByIdAsync(Guid contractId, CancellationToken cancellationToken = default) =>
        database.Contracts.FirstOrDefaultAsync(c => c.Id == contractId, cancellationToken);

    public Task<RepresentationContract?> GetByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default) =>
        database.Contracts.FirstOrDefaultAsync(c => c.PropertyId == propertyId, cancellationToken);

    public async Task<IReadOnlyList<RepresentationContract>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await database.Contracts
            .Where(c => c.SellerId == userId || c.BrokerId == userId)
            .OrderByDescending(c => c.SignedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RepresentationContract>> ListByBrokerAsync(Guid brokerId, CancellationToken cancellationToken = default) =>
        await database.Contracts.Where(c => c.BrokerId == brokerId).ToListAsync(cancellationToken);

    public void Add(RepresentationContract contract) => database.Contracts.Add(contract);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: RepresentationContractConfiguration.OneContractPerPropertyIndex,
        })
        {
            // The broker confirmed twice at the same moment: the other request saved the contract first.
            throw new BrokerOfferConflictException("The contract for this property is already signed.");
        }
    }
}
