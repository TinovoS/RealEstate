using Brokerage.Core.Entities;
using Brokerage.Core.Exceptions;

namespace Brokerage.Tests;

/// <summary>Signing the contract, without HTTP.</summary>
public sealed class RepresentationContractTests
{
    private static readonly DateTimeOffset Now = BrokerageTestData.Now;

    [Fact]
    public void Sign_AcceptedOffer_TakesThePartiesAndTheAgreedPrice()
    {
        var (property, offer) = AcceptedOffer();

        var contract = RepresentationContract.Sign(property, offer, " broker@test.local ", Now.AddHours(1));

        Assert.Equal(property.PropertyId, contract.PropertyId);
        Assert.Equal(offer.Id, contract.OfferId);
        Assert.Equal(property.SellerId, contract.SellerId);
        Assert.Equal("seller@test.local", contract.SellerEmail);
        Assert.Equal(offer.BrokerId, contract.BrokerId);
        Assert.Equal("broker@test.local", contract.BrokerEmail);
        Assert.Equal(175_000m, contract.AgreedPrice);
        Assert.Equal(Now.AddHours(1), contract.SignedAt);
        Assert.True(contract.IsPartyTo(property.SellerId));
        Assert.True(contract.IsPartyTo(offer.BrokerId));
        Assert.False(contract.IsPartyTo(Guid.NewGuid()));
    }

    [Fact]
    public void Sign_PendingOffer_Conflicts()
    {
        var property = OpenProperty.Create(Guid.NewGuid(), Guid.NewGuid(), "Stan", "Beograd", Now);
        var offer = NewOffer(property);

        Assert.Throws<BrokerOfferConflictException>(() => RepresentationContract.Sign(property, offer, "broker@test.local", Now));
    }

    [Fact]
    public void Sign_RejectedOffer_Conflicts()
    {
        var property = OpenProperty.Create(Guid.NewGuid(), Guid.NewGuid(), "Stan", "Beograd", Now);
        var chosen = NewOffer(property);
        var rejected = NewOffer(property);
        chosen.Accept(Now);
        property.ChooseBroker(chosen.Id, "seller@test.local", Now);
        rejected.CloseBecauseAnotherWasChosen(Now);

        Assert.Throws<BrokerOfferConflictException>(() => RepresentationContract.Sign(property, rejected, "broker@test.local", Now));
    }

    private static (OpenProperty, BrokerOffer) AcceptedOffer()
    {
        var property = OpenProperty.Create(Guid.NewGuid(), Guid.NewGuid(), "Stan", "Beograd", Now);
        var offer = NewOffer(property);
        offer.Accept(Now);
        property.ChooseBroker(offer.Id, "seller@test.local", Now);
        return (property, offer);
    }

    private static BrokerOffer NewOffer(OpenProperty property) =>
        BrokerOffer.Create(property.PropertyId, Guid.NewGuid(), "Test Broker", 175_000m, "Dobra poruka za prodavca.", Now.AddDays(7), Now);
}
