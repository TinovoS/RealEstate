using Property.Core.Entities;

namespace Property.Api.Models.Properties;

/// <summary>The cadastre check as the seller and the representing broker see it. Never public.</summary>
public sealed class PropertyCadastreCheckResponse
{
    /// <summary>The property.</summary>
    public required Guid PropertyId { get; init; }

    /// <inheritdoc cref="CadastreCheck.OwnerName"/>
    public required string OwnerName { get; init; }

    /// <inheritdoc cref="CadastreCheck.Encumbrances"/>
    public required string Encumbrances { get; init; }

    /// <inheritdoc cref="CadastreCheck.IsRegisteredInCadastre"/>
    public required bool IsRegisteredInCadastre { get; init; }

    /// <inheritdoc cref="CadastreCheck.Note"/>
    public required string Note { get; init; }

    /// <inheritdoc cref="CadastreCheck.OwnerMatchesSeller"/>
    public required bool OwnerMatchesSeller { get; init; }

    /// <inheritdoc cref="CadastreCheck.PowerOfAttorneyNote"/>
    public string? PowerOfAttorneyNote { get; init; }

    /// <summary>Where to download the power of attorney; <c>null</c> while there is none.</summary>
    public string? PowerOfAttorneyUrl { get; init; }

    /// <inheritdoc cref="CadastreCheck.IsVerified"/>
    public required bool IsVerified { get; init; }

    /// <inheritdoc cref="CadastreCheck.CheckedAt"/>
    public required DateTimeOffset CheckedAt { get; init; }

    /// <summary>Creates the response from a property that has a cadastre check.</summary>
    public static PropertyCadastreCheckResponse FromProperty(RealEstateProperty property)
    {
        var check = property.CadastreCheck
            ?? throw new ArgumentException("The property has no cadastre check.", nameof(property));

        return new PropertyCadastreCheckResponse
        {
            PropertyId = property.Id,
            OwnerName = check.OwnerName,
            Encumbrances = check.Encumbrances,
            IsRegisteredInCadastre = check.IsRegisteredInCadastre,
            Note = check.Note,
            OwnerMatchesSeller = check.OwnerMatchesSeller,
            PowerOfAttorneyNote = check.PowerOfAttorneyNote,
            PowerOfAttorneyUrl = check.HasPowerOfAttorney ? $"/properties/{property.Id}/cadastre/power-of-attorney" : null,
            IsVerified = check.IsVerified,
            CheckedAt = check.CheckedAt,
        };
    }
}
