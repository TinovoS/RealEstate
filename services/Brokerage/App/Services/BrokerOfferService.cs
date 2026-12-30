using Brokerage.App.DTOs;
using Brokerage.Core.Entities;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Brokerage.App.Services;

/// <inheritdoc />
public sealed class BrokerOfferService(
    IBrokerOfferRepository offers,
    IOpenPropertyRepository properties,
    TimeProvider time,
    ILogger<BrokerOfferService> logger) : IBrokerOfferService
{
    public async Task<BrokerOfferResponse> CreateAsync(
        Guid brokerId, string? brokerName, CreateBrokerOfferRequest request, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();

        // All field errors at once (400) before looking anything up.
        var errors = BrokerOffer.Validate(request.Amount, request.Message, request.ValidUntil, now);
        if (request.PropertyId is null || request.PropertyId == Guid.Empty)
        {
            errors["PropertyId"] = ["PropertyId is required."];
        }

        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }

        var propertyId = request.PropertyId!.Value;
        var property = await properties.GetByIdAsync(propertyId, cancellationToken)
            ?? throw new OpenPropertyNotFoundException(propertyId);

        if (!property.IsAcceptingOffers)
        {
            throw new BrokerOfferConflictException("The seller already chose a broker for this property.");
        }

        var pending = await offers.FindPendingAsync(propertyId, brokerId, cancellationToken);
        if (pending is not null)
        {
            if (pending.IsActiveAt(now))
            {
                throw new BrokerOfferConflictException("You already have an active offer for this property. Withdraw it first to send a new one.");
            }

            // The old one expired: store that first, so the "one pending offer" index lets the new one in.
            pending.MarkExpired(now);
            await offers.SaveChangesAsync(cancellationToken);
        }

        var offer = BrokerOffer.Create(propertyId, brokerId, brokerName, request.Amount, request.Message, request.ValidUntil, now);
        offers.Add(offer);
        await offers.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Broker {BrokerId} sent offer {OfferId} for property {PropertyId}.", brokerId, offer.Id, propertyId);

        return BrokerOfferResponse.From(offer, property, now);
    }

    public async Task<IReadOnlyList<BrokerOfferResponse>> ListMineAsync(Guid brokerId, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var mine = await offers.ListByBrokerAsync(brokerId, cancellationToken);
        var propertyIds = mine.Select(offer => offer.PropertyId).Distinct().ToList();
        var byId = (await properties.ListByIdsAsync(propertyIds, cancellationToken)).ToDictionary(p => p.PropertyId);

        return mine.Select(offer => BrokerOfferResponse.From(offer, byId.GetValueOrDefault(offer.PropertyId), now)).ToList();
    }

    public async Task<BrokerOfferResponse> GetMineAsync(Guid brokerId, Guid offerId, CancellationToken cancellationToken = default)
    {
        var offer = await GetOwnedAsync(brokerId, offerId, cancellationToken);

        return await ToResponseAsync(offer, cancellationToken);
    }

    public async Task<BrokerOfferResponse> WithdrawAsync(Guid brokerId, Guid offerId, CancellationToken cancellationToken = default)
    {
        var offer = await GetOwnedAsync(brokerId, offerId, cancellationToken);

        offer.Withdraw(time.GetUtcNow());
        await offers.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Broker {BrokerId} withdrew offer {OfferId}.", brokerId, offerId);

        return await ToResponseAsync(offer, cancellationToken);
    }

    // Another broker's offer answers "not found" too, so nobody learns that it exists.
    private async Task<BrokerOffer> GetOwnedAsync(Guid brokerId, Guid offerId, CancellationToken cancellationToken)
    {
        var offer = await offers.GetByIdAsync(offerId, cancellationToken);

        return offer is not null && offer.IsMadeBy(brokerId) ? offer : throw new BrokerOfferNotFoundException(offerId);
    }

    private async Task<BrokerOfferResponse> ToResponseAsync(BrokerOffer offer, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(offer.PropertyId, cancellationToken);

        return BrokerOfferResponse.From(offer, property, time.GetUtcNow());
    }
}
