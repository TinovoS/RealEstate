namespace Identity.Infrastructure.PostgreSql;

/// <summary>Database settings from the <c>ConnectionStrings</c> section.</summary>
public sealed class PostgreSqlOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "ConnectionStrings";

    /// <summary>Connection string of <c>auth_db</c>. Without a password, the service logs in with a Microsoft Entra token.</summary>
    public string? AuthDb { get; init; }
}
