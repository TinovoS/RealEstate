namespace Property.Core.Entities;

/// <summary>What the broker found in the cadastre. <see cref="Validate"/> checks the rules.</summary>
public sealed class CadastreCheckDetails
{
    /// <summary>Longest allowed owner name.</summary>
    public const int MaxOwnerNameLength = 200;

    /// <summary>Longest allowed encumbrances, note or power of attorney note.</summary>
    public const int MaxTextLength = 2000;

    /// <summary>The owner written in the cadastre.</summary>
    public required string OwnerName { get; init; }

    /// <summary>Mortgages and other encumbrances; empty when there are none.</summary>
    public string? Encumbrances { get; init; }

    /// <summary>Whether the property is registered in the cadastre, as the broker found it.</summary>
    public required bool IsRegisteredInCadastre { get; init; }

    /// <summary>Anything else the broker wants to write down.</summary>
    public string? Note { get; init; }

    /// <summary>Whether the owner in the cadastre is the seller. The broker compares the names.</summary>
    public required bool OwnerMatchesSeller { get; init; }

    /// <summary>Why a power of attorney is needed and from whom. Required when the owner is not the seller.</summary>
    public string? PowerOfAttorneyNote { get; init; }

    /// <summary>The errors by field; empty when the details are valid.</summary>
    public IReadOnlyDictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(OwnerName))
        {
            errors[nameof(OwnerName)] = ["Owner name is required."];
        }
        else if (OwnerName.Trim().Length > MaxOwnerNameLength)
        {
            errors[nameof(OwnerName)] = [$"Owner name can have at most {MaxOwnerNameLength} characters."];
        }

        CheckLength(errors, nameof(Encumbrances), Encumbrances);
        CheckLength(errors, nameof(Note), Note);
        CheckLength(errors, nameof(PowerOfAttorneyNote), PowerOfAttorneyNote);

        if (!OwnerMatchesSeller && string.IsNullOrWhiteSpace(PowerOfAttorneyNote))
        {
            errors[nameof(PowerOfAttorneyNote)] = ["When the owner is not the seller, write which power of attorney is needed."];
        }

        return errors;
    }

    private static void CheckLength(Dictionary<string, string[]> errors, string field, string? value)
    {
        if (value is not null && value.Trim().Length > MaxTextLength)
        {
            errors[field] = [$"{field} can have at most {MaxTextLength} characters."];
        }
    }
}
