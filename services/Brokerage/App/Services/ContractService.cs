using Brokerage.App.DTOs;
using Brokerage.Core.Entities;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using Microsoft.Extensions.Logging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace Brokerage.App.Services;

/// <inheritdoc />
public sealed partial class ContractService(
    IContractRepository contracts,
    IBrokerOfferRepository offers,
    IOpenPropertyRepository properties,
    IEventPublisher events,
    TimeProvider time,
    ILogger<ContractService> logger) : IContractService
{
    public async Task<ContractResponse> SignAsync(
        Guid brokerId, string brokerEmail, SignContractRequest request, CancellationToken cancellationToken = default)
    {
        if (request.OfferId is null || request.OfferId == Guid.Empty)
        {
            throw new BusinessRuleViolationException(new Dictionary<string, string[]> { ["OfferId"] = ["OfferId is required."] });
        }

        var offerId = request.OfferId.Value;
        var offer = await offers.GetByIdAsync(offerId, cancellationToken);
        var property = offer is null ? null : await properties.GetByIdAsync(offer.PropertyId, cancellationToken);

        if (offer is null || property is null || !offer.IsMadeBy(brokerId))
        {
            throw new BrokerOfferNotFoundException(offerId);
        }

        if (await contracts.GetByPropertyAsync(property.PropertyId, cancellationToken) is not null)
        {
            throw new BrokerOfferConflictException("The contract for this property is already signed.");
        }

        var contract = RepresentationContract.Sign(property, offer, brokerEmail, time.GetUtcNow());
        contracts.Add(contract);
        await contracts.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Contract {ContractId} signed: broker {BrokerId} represents property {PropertyId}.", contract.Id, brokerId, property.PropertyId);

        await PublishSignedAsync(contract, cancellationToken);

        return ContractResponse.From(contract, property);
    }

    public async Task<IReadOnlyList<ContractResponse>> ListMineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var mine = await contracts.ListForUserAsync(userId, cancellationToken);
        var propertyIds = mine.Select(contract => contract.PropertyId).Distinct().ToList();
        var byId = (await properties.ListByIdsAsync(propertyIds, cancellationToken)).ToDictionary(p => p.PropertyId);

        return mine.Select(contract => ContractResponse.From(contract, byId.GetValueOrDefault(contract.PropertyId))).ToList();
    }

    public async Task<ContractResponse> GetMineAsync(Guid userId, Guid contractId, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByIdAsync(contractId, cancellationToken);

        if (contract is null || !contract.IsPartyTo(userId))
        {
            throw new ContractNotFoundException(contractId);
        }

        return ContractResponse.From(contract, await properties.GetByIdAsync(contract.PropertyId, cancellationToken));
    }

    public async Task RecordSaleAsync(SaleCompleted sale, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByPropertyAsync(sale.PropertyId, cancellationToken);

        if (contract is null || contract.SellerId != sale.SellerId || contract.BrokerId != sale.BrokerId)
        {
            throw new ContractNotFoundException(sale.PropertyId);
        }

        if (contract.RecordSale(sale.SaleId, time.GetUtcNow()))
        {
            await contracts.SaveChangesAsync(cancellationToken);
            LogSaleRecorded(logger, contract.Id, sale.SaleId);
        }
    }

    public async Task RecordFailedSaleAsync(SaleFailed sale, CancellationToken cancellationToken = default)
    {
        var contract = await contracts.GetByPropertyAsync(sale.PropertyId, cancellationToken);

        if (contract is null || contract.BrokerId != sale.BrokerId)
        {
            throw new ContractNotFoundException(sale.PropertyId);
        }

        if (contract.RecordFailedSale(time.GetUtcNow()))
        {
            await contracts.SaveChangesAsync(cancellationToken);
            LogFailedSaleRecorded(logger, contract.Id);
        }
    }

    [LoggerMessage(LogLevel.Information, "Contract {ContractId}: the property was sold in sale {SaleId}")]
    private static partial void LogSaleRecorded(ILogger logger, Guid contractId, Guid saleId);

    [LoggerMessage(LogLevel.Information, "Contract {ContractId}: a sale failed")]
    private static partial void LogFailedSaleRecorded(ILogger logger, Guid contractId);

    private async Task PublishSignedAsync(RepresentationContract contract, CancellationToken cancellationToken)
    {
        try
        {
            await events.PublishAsync(new BrokerContractSigned
            {
                PropertyId = contract.PropertyId,
                SellerId = contract.SellerId,
                SellerEmail = contract.SellerEmail,
                BrokerId = contract.BrokerId,
                BrokerEmail = contract.BrokerEmail,
                AgreedPrice = contract.AgreedPrice,
            }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Contract {ContractId} is signed, but BrokerContractSigned was not published.", contract.Id);
        }
    }
}
