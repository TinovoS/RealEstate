using Property.Core.Enums;

namespace Property.Core.Entities;

/// <summary>
/// The broker's check of the property in the cadastre. It changes only through <see cref="RealEstateProperty"/>,
/// which checks who may record it and when.
/// </summary>
public sealed class CadastreCheck
{
    // For EF Core.
    private CadastreCheck()
    {
        OwnerName = Encumbrances = Note = string.Empty;
    }

    internal CadastreCheck(CadastreCheckDetails details, DateTimeOffset now)
        : this()
    {
        Update(details, now);
    }

    /// <inheritdoc cref="CadastreCheckDetails.OwnerName"/>
    public string OwnerName { get; private set; }

    /// <inheritdoc cref="CadastreCheckDetails.Encumbrances"/>
    public string Encumbrances { get; private set; }

    /// <inheritdoc cref="CadastreCheckDetails.IsRegisteredInCadastre"/>
    public bool IsRegisteredInCadastre { get; private set; }

    /// <inheritdoc cref="CadastreCheckDetails.Note"/>
    public string Note { get; private set; }

    /// <inheritdoc cref="CadastreCheckDetails.OwnerMatchesSeller"/>
    public bool OwnerMatchesSeller { get; private set; }

    /// <inheritdoc cref="CadastreCheckDetails.PowerOfAttorneyNote"/>
    public string? PowerOfAttorneyNote { get; private set; }

    /// <summary>The format of the power of attorney file; <c>null</c> while there is none.</summary>
    public DocumentFileType? PowerOfAttorneyFileType { get; private set; }

    /// <summary>Size of the power of attorney file in bytes.</summary>
    public long? PowerOfAttorneySizeBytes { get; private set; }

    /// <summary>When the power of attorney was added.</summary>
    public DateTimeOffset? PowerOfAttorneyAddedAt { get; private set; }

    /// <summary>When the broker last recorded the check.</summary>
    public DateTimeOffset CheckedAt { get; private set; }

    /// <summary>True when a power of attorney file is there.</summary>
    public bool HasPowerOfAttorney => PowerOfAttorneyFileType is not null;

    /// <summary>The badge "Cadastre checked": the owner is the seller, or the power of attorney is there.</summary>
    public bool IsVerified => OwnerMatchesSeller || HasPowerOfAttorney;

    internal void Update(CadastreCheckDetails details, DateTimeOffset now)
    {
        OwnerName = details.OwnerName.Trim();
        Encumbrances = details.Encumbrances?.Trim() ?? string.Empty;
        IsRegisteredInCadastre = details.IsRegisteredInCadastre;
        Note = details.Note?.Trim() ?? string.Empty;
        OwnerMatchesSeller = details.OwnerMatchesSeller;
        PowerOfAttorneyNote = details.OwnerMatchesSeller ? null : details.PowerOfAttorneyNote?.Trim();
        CheckedAt = now;

        // The seller is the owner, so the power of attorney is no longer needed.
        if (details.OwnerMatchesSeller)
        {
            PowerOfAttorneyFileType = null;
            PowerOfAttorneySizeBytes = null;
            PowerOfAttorneyAddedAt = null;
        }
    }

    internal void AttachPowerOfAttorney(DocumentFileType fileType, long sizeBytes, DateTimeOffset now)
    {
        PowerOfAttorneyFileType = fileType;
        PowerOfAttorneySizeBytes = sizeBytes;
        PowerOfAttorneyAddedAt = now;
    }
}
