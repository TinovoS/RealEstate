using Property.Core.Entities;
using Property.Core.Exceptions;
using Property.Core.Interfaces;

namespace Property.Api.Services.Properties;

/// <summary>The broker's check of a property in the cadastre, and the power of attorney when the owner is not the seller.</summary>
public sealed partial class PropertyCadastreService(
    IPropertyRepository propertyRepository,
    IImageStorage fileStorage,
    TimeProvider timeProvider,
    ILogger<PropertyCadastreService> logger)
{
    /// <summary>Gets a property whose cadastre check the user may see: the seller's or the representing broker's.</summary>
    /// <exception cref="PropertyNotFoundException">No such property, or the user is neither its seller nor its broker.</exception>
    public async Task<RealEstateProperty> GetPropertyAsync(Guid userId, Guid propertyId, CancellationToken cancellationToken = default)
    {
        var property = await propertyRepository.GetByIdAsync(propertyId, cancellationToken);

        if (property is null || !property.CanSeeCadastreCheck(userId))
        {
            throw new PropertyNotFoundException(propertyId);
        }

        return property;
    }

    /// <summary>The representing broker records or corrects the check.</summary>
    public async Task<RealEstateProperty> RecordCheckAsync(
        Guid brokerId,
        Guid propertyId,
        CadastreCheckDetails details,
        CancellationToken cancellationToken = default)
    {
        var property = await GetRepresentedPropertyAsync(brokerId, propertyId, cancellationToken);

        var removedKey = property.RecordCadastreCheck(brokerId, details, timeProvider.GetUtcNow());
        await propertyRepository.SaveChangesAsync(cancellationToken);

        if (removedKey is not null)
        {
            await fileStorage.DeleteAsync(removedKey, CancellationToken.None);
        }

        LogCheckRecorded(logger, propertyId, brokerId, property.IsCadastreVerified);

        return property;
    }

    /// <summary>The representing broker adds or replaces the power of attorney (PDF, JPEG or PNG).</summary>
    public async Task<RealEstateProperty> AttachPowerOfAttorneyAsync(
        Guid brokerId,
        Guid propertyId,
        Stream content,
        string? fileName,
        CancellationToken cancellationToken = default)
    {
        var property = await GetRepresentedPropertyAsync(brokerId, propertyId, cancellationToken);

        // The controller limits the request size, so the whole file fits in memory.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        var header = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, DocumentFileRules.HeaderLength));
        var fileType = DocumentFileRules.DetectType(header)
            ?? throw new BusinessRuleViolationException(new Dictionary<string, string[]>
            {
                ["File"] = [$"'{fileName}' is not a PDF, JPEG or PNG file."],
            });

        var previousKey = property.AttachPowerOfAttorney(brokerId, fileType, buffer.Length, timeProvider.GetUtcNow());
        var newKey = property.PowerOfAttorneyKey!;

        // The file first, then the database; if the database fails, remove a new file again.
        buffer.Position = 0;
        await fileStorage.SaveAsync(newKey, buffer, cancellationToken);
        try
        {
            await propertyRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (newKey != previousKey)
            {
                await fileStorage.DeleteAsync(newKey, CancellationToken.None);
            }

            throw;
        }

        if (previousKey is not null && previousKey != newKey)
        {
            await fileStorage.DeleteAsync(previousKey, CancellationToken.None);
        }

        LogPowerOfAttorneyAdded(logger, propertyId, brokerId);

        return property;
    }

    /// <summary>Opens the power of attorney for the seller or the representing broker.</summary>
    /// <exception cref="PropertyNotFoundException">No such property, no power of attorney, or the user may not see it.</exception>
    public async Task<(Stream Content, string ContentType)> OpenPowerOfAttorneyAsync(
        Guid userId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var property = await GetPropertyAsync(userId, propertyId, cancellationToken);

        if (property.CadastreCheck?.PowerOfAttorneyFileType is not { } fileType
            || await fileStorage.OpenReadAsync(property.PowerOfAttorneyKey!, cancellationToken) is not { } content)
        {
            throw new PropertyNotFoundException(propertyId);
        }

        return (content, DocumentFileRules.ContentType(fileType));
    }

    private async Task<RealEstateProperty> GetRepresentedPropertyAsync(Guid brokerId, Guid propertyId, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetByIdAsync(propertyId, cancellationToken);

        if (property is null || !property.IsRepresentedBy(brokerId))
        {
            throw new PropertyNotFoundException(propertyId);
        }

        return property;
    }

    [LoggerMessage(LogLevel.Information, "Cadastre check of property {PropertyId} recorded by broker {BrokerId}, verified: {IsVerified}")]
    private static partial void LogCheckRecorded(ILogger logger, Guid propertyId, Guid brokerId, bool isVerified);

    [LoggerMessage(LogLevel.Information, "Power of attorney for property {PropertyId} added by broker {BrokerId}")]
    private static partial void LogPowerOfAttorneyAdded(ILogger logger, Guid propertyId, Guid brokerId);
}
