using Brokerage.App.DTOs;
using Brokerage.Core.Entities;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using Microsoft.Extensions.Logging;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace Brokerage.App.Services;

/// <inheritdoc />
public sealed class ContractService(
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

        // Another broker's offer answers "not found" too, so nobody learns that it exists.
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

    // After saving, as the team agreed (no outbox): if RabbitMQ is down the contract stays signed and the error is logged.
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
