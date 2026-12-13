using System.ComponentModel.DataAnnotations;

namespace Notification.Api.Security;

/// <summary>
/// The shared secret that other services send in the <c>X-Api-Key</c> header (section <c>ApiKey</c>).
/// Checked at startup: without a key of at least 32 characters the service does not start.
/// </summary>
public sealed class ApiKeyOptions
{
    public const string SectionName = "ApiKey";
    public const string HeaderName = "X-Api-Key";

    [Required]
    [MinLength(32)]
    public string Key { get; set; } = string.Empty;
}
