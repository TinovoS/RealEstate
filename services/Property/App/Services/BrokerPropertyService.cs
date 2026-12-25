using Microsoft.Extensions.Logging;
using Property.App.DTOs;
using Property.Core.Enums;
using Property.Core.Interfaces;
using RealEstate.Contracts.Events;

namespace Property.App.Services;

/// <inheritdoc />
public sealed class BrokerPropertyService(
    IPropertyRepository properties,
    TimeProvider clock,
    ILogger<BrokerPropertyService> logger) : IBrokerPropertyService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<BrokerPropertyResponse>> ListRepresentedAsync(Guid brokerId, CancellationToken cancellationToken) =>
        (await properties.ListByBrokerAsync(brokerId, cancellationToken)).Select(BrokerPropertyResponse.From).ToList();

    /// <inheritdoc />
    public async Task<BrokerPropertyResponse> GetRepresentedAsync(Guid brokerId, Guid propertyId, CancellationToken cancellationToken) =>
        BrokerPropertyResponse.From(await properties.GetRepresentedAsync(brokerId, propertyId, cancellationToken));

    /// <inheritdoc />
    public async Task<BrokerPropertyResponse> UpdateListingAsync(
        Guid brokerId, Guid propertyId, PropertyDetailsRequest request, CancellationToken cancellationToken)
    {
        var property = await properties.GetRepresentedAsync(brokerId, propertyId, cancellationToken);

        // The broker never sees the expected price, so the form has none; the domain keeps the seller's anyway.
        var details = (request with { ExpectedPrice = property.ExpectedPrice }).ToDetails();
        property.UpdateListing(details, clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        return BrokerPropertyResponse.From(property);
    }

    /// <inheritdoc />
    public async Task AssignBrokerAsync(BrokerContractSigned signed, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(signed.PropertyId, cancellationToken)
            ?? throw new InvalidOperationException($"BrokerContractSigned for unknown property {signed.PropertyId}.");

        if (property.SellerId != signed.SellerId)
        {
            throw new InvalidOperationException($"BrokerContractSigned for property {signed.PropertyId} names another seller.");
        }

        // RabbitMQ can deliver an event twice; the second time there is nothing left to do.
        if (property.Status != PropertyStatus.OpenForBrokers && property.IsRepresentedBy(signed.BrokerId))
        {
            logger.LogInformation("Property {PropertyId} is already represented by broker {BrokerId}; the event is ignored.", property.Id, signed.BrokerId);
            return;
        }

        // Any other status throws 409-style PropertyStatusConflictException: after the retries the message
        // ends in the property-broker-contract-signed_error queue, where someone can look at it.
        property.AssignBroker(signed.BrokerId, signed.AgreedPrice, clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Property {PropertyId} is now represented by broker {BrokerId} at {AgreedPrice} EUR.", property.Id, signed.BrokerId, signed.AgreedPrice);
    }
}
