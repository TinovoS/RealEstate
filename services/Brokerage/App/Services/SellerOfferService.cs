using Brokerage.App.DTOs;
using Brokerage.Core.Entities;
using Brokerage.Core.Enums;
using Brokerage.Core.Exceptions;
using Brokerage.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Brokerage.App.Services;

/// <inheritdoc />
public sealed class SellerOfferService(
    IBrokerOfferRepository offers,
    IOpenPropertyRepository properties,
    TimeProvider time,
    ILogger<SellerOfferService> logger) : ISellerOfferService
{
    public async Task<PropertyOffersResponse> ListForPropertyAsync(
        Guid sellerId, Guid propertyId, CancellationToken cancellationToken = default)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        // Another seller's property answers "not found" too, so nobody learns which offers it has.
        if (property is null || !property.IsOwnedBy(sellerId))
        {
            throw new OpenPropertyNotFoundException(propertyId);
        }

        return await ToResponseAsync(property, cancellationToken);
    }

    public async Task<PropertyOffersResponse> AcceptAsync(
        Guid sellerId, string sellerEmail, Guid offerId, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var offer = await offers.GetByIdAsync(offerId, cancellationToken);
        var property = offer is null ? null : await properties.GetByIdAsync(offer.PropertyId, cancellationToken);

        if (offer is null || property is null || !property.IsOwnedBy(sellerId))
        {
            throw new BrokerOfferNotFoundException(offerId);
        }

        // Check both before changing either, so a 409 leaves nothing half-changed.
        if (!property.IsAcceptingOffers)
        {
            throw new BrokerOfferConflictException("A broker was already chosen for this property.");
        }

        offer.Accept(now); // 409 when the offer is no longer active
        property.ChooseBroker(offer.Id, sellerEmail, now);

        foreach (var other in await offers.ListByPropertyAsync(property.PropertyId, cancellationToken))
        {
            if (other.Id != offer.Id)
            {
                other.CloseBecauseAnotherWasChosen(now);
            }
        }

        // One save for the property and all its offers; the property's xmin stops a second choice at the same moment.
        await offers.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seller {SellerId} accepted offer {OfferId} of broker {BrokerId} for property {PropertyId}.",
            sellerId, offer.Id, offer.BrokerId, property.PropertyId);

        return await ToResponseAsync(property, cancellationToken);
    }

    private async Task<PropertyOffersResponse> ToResponseAsync(OpenProperty property, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var all = await offers.ListByPropertyAsync(property.PropertyId, cancellationToken);
        var ordered = all
            .OrderByDescending(offer => offer.Status == BrokerOfferStatus.Accepted)
            .ThenByDescending(offer => offer.IsActiveAt(now))
            .ThenByDescending(offer => offer.IsActiveAt(now) ? offer.Amount : 0)
            .ThenByDescending(offer => offer.CreatedAt);

        return new PropertyOffersResponse
        {
            PropertyId = property.PropertyId,
            PropertyTitle = property.Title,
            ChosenOfferId = property.ChosenOfferId,
            BrokerChosenAt = property.BrokerChosenAt,
            Offers = ordered.Select(offer => SellerOfferResponse.From(offer, now)).ToList(),
        };
    }
}
