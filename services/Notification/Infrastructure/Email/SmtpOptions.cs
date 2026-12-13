using System.ComponentModel.DataAnnotations;

namespace Notification.Infrastructure.Email;

/// <summary>Mail server settings, section <c>Smtp</c>. Locally this is Mailpit.</summary>
public sealed class SmtpOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Smtp";

    /// <summary>Mail server host, e.g. <c>localhost</c> or <c>mailpit</c>.</summary>
    [Required]
    public string Host { get; set; } = string.Empty;

    /// <summary>Mail server port. Mailpit listens on 1025.</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 1025;

    /// <summary>Encryption: <c>None</c> (Mailpit), <c>StartTls</c> or <c>SslOnConnect</c>.</summary>
    public SmtpSecurity Security { get; set; } = SmtpSecurity.None;

    /// <summary>Sender address.</summary>
    [Required]
    [EmailAddress]
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>Sender name that mail apps show.</summary>
    public string FromName { get; set; } = "RealEstate";

    /// <summary>How long one send may take, in seconds.</summary>
    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 10;
}

/// <summary>Encryption of the connection to the mail server.</summary>
public enum SmtpSecurity
{
    /// <summary>Plain connection. Only for a local test server such as Mailpit.</summary>
    None,

    /// <summary>Starts plain, then switches to TLS (usually port 587).</summary>
    StartTls,

    /// <summary>TLS from the first byte (usually port 465).</summary>
    SslOnConnect,
}
