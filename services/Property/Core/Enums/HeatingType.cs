namespace Property.Core.Enums;

/// <summary>Heating. Stored as text.</summary>
public enum HeatingType
{
    /// <summary>Bez grejanja.</summary>
    None,

    /// <summary>Centralno (daljinsko) grejanje.</summary>
    District,

    /// <summary>Etažno grejanje na gas.</summary>
    GasBoiler,

    /// <summary>Struja (radijatori, klima).</summary>
    Electric,

    /// <summary>TA peć.</summary>
    StorageHeater,

    /// <summary>Toplotna pumpa.</summary>
    HeatPump,

    /// <summary>Čvrsto gorivo (drva, ugalj, pelet).</summary>
    SolidFuel,
}
