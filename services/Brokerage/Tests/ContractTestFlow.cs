using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Brokerage.Tests;

/// <summary>Signs a contract the way the users do: offer, accept, confirm.</summary>
internal static class ContractTestFlow
{
    /// <summary>The broker offers, the seller accepts and the broker confirms. Returns the property id.</summary>
    public static async Task<Guid> SignAsync(BrokerageApiFactory factory, HttpClient seller, Guid sellerId, HttpClient broker)
    {
        var property = factory.OpenProperties.AddOpen(sellerId);

        var offer = await broker.PostAsJsonAsync("/broker-offers", new
        {
            propertyId = property.PropertyId,
            amount = 150_000m,
            message = "Prodajem slične stanove za mesec dana.",
            validUntil = factory.Clock.Now.AddDays(30),
        });
        Assert.Equal(HttpStatusCode.Created, offer.StatusCode);
        using var offerBody = JsonDocument.Parse(await offer.Content.ReadAsStringAsync());
        var offerId = offerBody.RootElement.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.OK, (await seller.PostAsync($"/broker-offers/{offerId}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await broker.PostAsJsonAsync("/contracts", new { offerId })).StatusCode);

        return property.PropertyId;
    }
}
