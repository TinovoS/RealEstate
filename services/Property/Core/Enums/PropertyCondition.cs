namespace Property.Core.Enums;

/// <summary>State of the building or space. Stored as text.</summary>
public enum PropertyCondition
{
    /// <summary>Novogradnja.</summary>
    New,

    /// <summary>Renovirano.</summary>
    Renovated,

    /// <summary>Dobro stanje, useljivo.</summary>
    Good,

    /// <summary>Za renoviranje.</summary>
    NeedsRenovation,

    /// <summary>U izgradnji.</summary>
    UnderConstruction,
}
