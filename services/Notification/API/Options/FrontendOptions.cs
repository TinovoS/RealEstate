using System.ComponentModel.DataAnnotations;

namespace Notification.Api.Options;

/// <summary>Where the frontend runs, for links in emails (section <c>Frontend</c>). Checked at startup.</summary>
public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    [Required]
    [Url]
    public string Url { get; set; } = "http://localhost:4200/";

    /// <summary>The base address, always ending with a slash so relative links keep the whole path.</summary>
    public Uri BaseUri => new(Url.EndsWith('/') ? Url : Url + "/");
}
