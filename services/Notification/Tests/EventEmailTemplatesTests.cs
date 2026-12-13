using Notification.App.Templates;
using RealEstate.Contracts.Events;

namespace Notification.Tests;

public sealed class EventEmailTemplatesTests
{
    private static readonly Guid PropertyId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SaleId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly EventEmailTemplates templates = new(new FrontendLinks(new Uri("http://localhost:4200/")));

    [Fact]
    public void ContactExchanged_EachSideGetsTheOthersAddress()
    {
        var emails = templates.For(new ContactExchanged
        {
            PropertyId = PropertyId,
            BrokerId = Guid.NewGuid(),
            BrokerEmail = "broker@example.com",
            BuyerId = Guid.NewGuid(),
            BuyerEmail = "buyer@example.com",
        });

        Assert.Equal(["broker@example.com", "buyer@example.com"], emails.Select(email => email.To));
        Assert.Contains("buyer@example.com", emails[0].Body);
        Assert.Contains("broker@example.com", emails[1].Body);
        Assert.All(emails, email => Assert.Contains($"http://localhost:4200/properties/{PropertyId}", email.Body));
    }

    [Fact]
    public void BrokerContractSigned_SellerAndBrokerSeeThePrice()
    {
        var emails = templates.For(new BrokerContractSigned
        {
            PropertyId = PropertyId,
            SellerId = Guid.NewGuid(),
            SellerEmail = "seller@example.com",
            BrokerId = Guid.NewGuid(),
            BrokerEmail = "broker@example.com",
            AgreedPrice = 125000m,
        });

        Assert.Equal(["seller@example.com", "broker@example.com"], emails.Select(email => email.To));
        Assert.All(emails, email => Assert.Contains("125,000.00", email.Body));
    }

    [Theory]
    [InlineData(1, "1 offer")]
    [InlineData(3, "3 offers")]
    public void AuctionClosed_BrokerGetsTheNumberOfOffers(int bidCount, string expected)
    {
        var email = Assert.Single(templates.For(new AuctionClosed
        {
            AuctionId = Guid.NewGuid(),
            PropertyId = PropertyId,
            BrokerEmail = "broker@example.com",
            BidCount = bidCount,
        }));

        Assert.Equal("broker@example.com", email.To);
        Assert.Contains(expected, email.Body);
    }

    [Theory]
    [InlineData(1, "7 days")]
    [InlineData(2, "30 days")]
    public void SaleFollowUpDue_BothSidesGetTheLinkToTheSale(int attempt, string expected)
    {
        var emails = templates.For(new SaleFollowUpDue
        {
            SaleId = SaleId,
            BrokerEmail = "broker@example.com",
            BuyerEmail = "buyer@example.com",
            Attempt = attempt,
        });

        Assert.Equal(["broker@example.com", "buyer@example.com"], emails.Select(email => email.To));
        Assert.All(emails, email =>
        {
            Assert.Contains(expected, email.Body);
            Assert.Contains($"http://localhost:4200/sales/{SaleId}", email.Body);
        });
    }

    [Fact]
    public void EmailVerificationRequested_UserGetsTheCode()
    {
        var email = Assert.Single(templates.For(new EmailVerificationRequested
        {
            UserId = Guid.NewGuid(),
            Email = "ana@example.com",
            Code = "482913",
        }));

        Assert.Equal("ana@example.com", email.To);
        Assert.Contains("482913", email.Body);
    }

    [Fact]
    public void Links_KeepAPathInTheFrontendAddress()
    {
        var links = new FrontendLinks(new Uri("https://example.com/app/"));

        Assert.Equal($"https://example.com/app/sales/{SaleId}", links.Sale(SaleId).ToString());
    }
}
