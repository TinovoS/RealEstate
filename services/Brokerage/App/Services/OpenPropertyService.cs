using Brokerage.Core.Entities;
using Brokerage.Core.Interfaces;
using Microsoft.Extensions.Logging;
using RealEstate.Contracts.Events;

namespace Brokerage.App.Services;

/// <inheritdoc />
public sealed class OpenPropertyService(
    IOpenPropertyRepository repository,
    TimeProvider time,
    ILogger<OpenPropertyService> logger) : IOpenPropertyService
{
    public async Task RecordAsync(PropertyOpenedForBrokers opened, CancellationToken cancellationToken = default)
    {
        var property = OpenProperty.Create(opened.PropertyId, opened.SellerId, opened.Title, opened.City, time.GetUtcNow());

        if (await repository.AddIfNewAsync(property, cancellationToken))
        {
            logger.LogInformation("Property {PropertyId} is open for broker offers.", opened.PropertyId);
        }
        else
        {
            logger.LogInformation("Property {PropertyId} was already open for broker offers; the event is ignored.", opened.PropertyId);
        }
    }
}
