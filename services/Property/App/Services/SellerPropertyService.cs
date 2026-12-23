using Microsoft.Extensions.Logging;
using Property.App.DTOs;
using Property.Core.Entities;
using Property.Core.Exceptions;
using Property.Core.Interfaces;
using RealEstate.Contracts;
using RealEstate.Contracts.Events;

namespace Property.App.Services;

/// <inheritdoc />
public sealed class SellerPropertyService(
    IPropertyRepository properties,
    IEventPublisher events,
    TimeProvider clock,
    ILogger<SellerPropertyService> logger) : ISellerPropertyService
{
    /// <inheritdoc />
    public async Task<SellerPropertyResponse> CreateAsync(Guid sellerId, PropertyDetailsRequest request, CancellationToken cancellationToken)
    {
        var property = RealEstateProperty.Create(sellerId, request.ToDetails(), clock.GetUtcNow());

        properties.Add(property);
        await properties.SaveChangesAsync(cancellationToken);

        return SellerPropertyResponse.From(property);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SellerPropertyResponse>> ListMineAsync(Guid sellerId, CancellationToken cancellationToken)
    {
        var mine = await properties.ListBySellerAsync(sellerId, cancellationToken);

        return mine.Select(SellerPropertyResponse.From).ToList();
    }

    /// <inheritdoc />
    public async Task<SellerPropertyResponse> GetMineAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken) =>
        SellerPropertyResponse.From(await GetOwnedAsync(sellerId, propertyId, cancellationToken));

    /// <inheritdoc />
    public async Task<SellerPropertyResponse> UpdateAsync(
        Guid sellerId, Guid propertyId, PropertyDetailsRequest request, CancellationToken cancellationToken)
    {
        var property = await GetOwnedAsync(sellerId, propertyId, cancellationToken);

        property.UpdateDetails(request.ToDetails(), clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        return SellerPropertyResponse.From(property);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await GetOwnedAsync(sellerId, propertyId, cancellationToken);

        property.EnsureCanBeDeleted();
        properties.Remove(property);
        await properties.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SellerPropertyResponse> OpenForBrokersAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await GetOwnedAsync(sellerId, propertyId, cancellationToken);

        property.OpenForBrokers(clock.GetUtcNow());
        await properties.SaveChangesAsync(cancellationToken);

        // Publish only after saving. No outbox: if RabbitMQ is down, the property stays open and the error is logged
        // (shared/Contracts/README.md, "Publish an event").
        try
        {
            await events.PublishAsync(new PropertyOpenedForBrokers
            {
                PropertyId = property.Id,
                SellerId = property.SellerId,
                Title = property.Title,
                City = property.City,
            }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Property {PropertyId} is open for brokers, but PropertyOpenedForBrokers was not published.", property.Id);
        }

        return SellerPropertyResponse.From(property);
    }

    // The property, if this seller owns it; otherwise "not found" for both cases.
    private async Task<RealEstateProperty> GetOwnedAsync(Guid sellerId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        return property is not null && property.IsOwnedBy(sellerId)
            ? property
            : throw new PropertyNotFoundException(propertyId);
    }
}
