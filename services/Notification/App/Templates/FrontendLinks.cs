namespace Notification.App.Templates;

/// <summary>Builds links to frontend pages for the emails.</summary>
/// <param name="BaseUrl">Address of the frontend, e.g. <c>http://localhost:4200/</c>.</param>
public sealed record FrontendLinks(Uri BaseUrl)
{
    /// <summary>The page of one property.</summary>
    public Uri Property(Guid propertyId) => new(BaseUrl, $"properties/{propertyId}");

    /// <summary>The page of one sale, where the broker and the buyer confirm the outcome.</summary>
    public Uri Sale(Guid saleId) => new(BaseUrl, $"sales/{saleId}");
}
