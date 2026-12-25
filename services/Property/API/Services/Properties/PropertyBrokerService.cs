using Property.App.DTOs;
using Property.Core.Entities;
using Property.Core.Exceptions;
using Property.Core.Interfaces;
using RealEstate.Contracts.Events;

namespace Property.Api.Services.Properties;

/// <summary>Rules for the broker who represents a property.</summary>
public sealed partial class PropertyBrokerService(
    IPropertyRepository propertyRepository,
    TimeProvider timeProvider,
    ILogger<PropertyBrokerService> logger)
{
    /// <summary>Gets the properties of a broker, newest contract first.</summary>
    public async Task<IReadOnlyList<RealEstateProperty>> GetRepresentedPropertiesAsync(
        Guid brokerId,
        CancellationToken cancellationToken = default)
    {
        return await propertyRepository.ListByBrokerAsync(brokerId, cancellationToken);
    }

    /// <summary>Gets one property of a broker. Another broker's property does not exist for the caller.</summary>
    public async Task<RealEstateProperty> GetRepresentedPropertyAsync(
        Guid brokerId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var property = await propertyRepository.GetByIdAsync(propertyId, cancellationToken);

        if (property is null || !property.IsRepresentedBy(brokerId))
        {
            throw new PropertyNotFoundException(propertyId);
        }

        return property;
    }

    /// <summary>Changes the listing. The expected price of the seller stays unchanged.</summary>
    public async Task<RealEstateProperty> UpdateListingAsync(
        Guid brokerId,
        Guid propertyId,
        PropertyDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        var property = await GetRepresentedPropertyAsync(brokerId, propertyId, cancellationToken);
        var details = (request with { ExpectedPrice = property.ExpectedPrice }).ToDetails();

        property.UpdateListing(details, timeProvider.GetUtcNow());
        await propertyRepository.SaveChangesAsync(cancellationToken);

        LogListingUpdated(logger, propertyId, brokerId);

        return property;
    }

    /// <summary>Gives the property to the broker from the contract. A repeated event changes nothing.</summary>
    public async Task AssignBrokerAsync(BrokerContractSigned contract, CancellationToken cancellationToken = default)
    {
        var property = await propertyRepository.GetByIdAsync(contract.PropertyId, cancellationToken);

        if (property is null || !property.IsOwnedBy(contract.SellerId))
        {
            throw new PropertyNotFoundException(contract.PropertyId);
        }

        if (property.IsRepresentedBy(contract.BrokerId))
        {
            return;
        }

        property.AssignBroker(contract.BrokerId, contract.AgreedPrice, timeProvider.GetUtcNow());
        await propertyRepository.SaveChangesAsync(cancellationToken);

        LogBrokerAssigned(logger, contract.PropertyId, contract.BrokerId);
    }

    [LoggerMessage(LogLevel.Information, "Listing of property {PropertyId} updated by broker {BrokerId}")]
    private static partial void LogListingUpdated(ILogger logger, Guid propertyId, Guid brokerId);

    [LoggerMessage(LogLevel.Information, "Property {PropertyId} represented by broker {BrokerId}")]
    private static partial void LogBrokerAssigned(ILogger logger, Guid propertyId, Guid brokerId);
}
