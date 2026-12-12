namespace Gateway.Api.Options;

// Origins for the browser frontend; never "*", because only known frontends may call the gateway.
public sealed class GatewayCorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];

    public bool HasValidOrigins() =>
        AllowedOrigins.Length > 0 && AllowedOrigins.All(origin => !string.IsNullOrWhiteSpace(origin) && origin.Trim() != "*");
}
