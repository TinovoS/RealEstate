using Property.Core.Entities;

namespace Property.Api.Models.Properties;

/// <summary>Body of <c>PUT /properties/{id}/cadastre</c>: what the broker found in the cadastre.</summary>
public sealed class PropertyCadastreCheckRequest
{
    /// <inheritdoc cref="CadastreCheckDetails.OwnerName"/>
    public required string OwnerName { get; init; }

    /// <inheritdoc cref="CadastreCheckDetails.Encumbrances"/>
    public string? Encumbrances { get; init; }

    /// <inheritdoc cref="CadastreCheckDetails.IsRegisteredInCadastre"/>
    public required bool IsRegisteredInCadastre { get; init; }

    /// <inheritdoc cref="CadastreCheckDetails.Note"/>
    public string? Note { get; init; }

    /// <inheritdoc cref="CadastreCheckDetails.OwnerMatchesSeller"/>
    public required bool OwnerMatchesSeller { get; init; }

    /// <inheritdoc cref="CadastreCheckDetails.PowerOfAttorneyNote"/>
    public string? PowerOfAttorneyNote { get; init; }

    /// <summary>The details for the domain, which checks the rules.</summary>
    public CadastreCheckDetails ToDetails()
    {
        return new CadastreCheckDetails
        {
            OwnerName = OwnerName,
            Encumbrances = Encumbrances,
            IsRegisteredInCadastre = IsRegisteredInCadastre,
            Note = Note,
            OwnerMatchesSeller = OwnerMatchesSeller,
            PowerOfAttorneyNote = PowerOfAttorneyNote,
        };
    }
}
