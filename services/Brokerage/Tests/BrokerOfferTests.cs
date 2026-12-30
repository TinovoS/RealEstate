using Brokerage.Core.Entities;
using Brokerage.Core.Enums;
using Brokerage.Core.Exceptions;

namespace Brokerage.Tests;

/// <summary>The rules of an offer, without HTTP.</summary>
public sealed class BrokerOfferTests
{
    private static readonly DateTimeOffset Now = BrokerageTestData.Now;

    [Fact]
    public void Create_ValidOffer_IsPending()
    {
        var offer = BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 185_000.50m, "  Prodajem za mesec dana.  ", Now.AddDays(14), Now);

        Assert.Equal(BrokerOfferStatus.Pending, offer.Status);
        Assert.Equal("Prodajem za mesec dana.", offer.Message);
        Assert.Equal(185_000.50m, offer.Amount);
        Assert.Equal(Now, offer.CreatedAt);
        Assert.Null(offer.ClosedAt);
        Assert.True(offer.IsActiveAt(Now));
    }

    [Theory]
    [InlineData(null, "Amount")]
    [InlineData(0d, "Amount")]
    [InlineData(-1d, "Amount")]
    [InlineData(1_000_000_001d, "Amount")]
    [InlineData(100.123, "Amount")]
    public void Create_BadAmount_FailsOnAmount(double? amount, string field)
    {
        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", (decimal?)amount, "Dobra poruka za prodavca.", Now.AddDays(1), Now));

        Assert.Equal([field], error.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  kratko  ")]
    public void Create_ShortMessage_FailsOnMessage(string? message)
    {
        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 100_000m, message, Now.AddDays(1), Now));

        Assert.Equal(["Message"], error.Errors.Keys);
    }

    [Fact]
    public void Create_LongMessage_FailsOnMessage()
    {
        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 100_000m, new string('a', BrokerOffer.MaxMessageLength + 1), Now.AddDays(1), Now));

        Assert.Equal(["Message"], error.Errors.Keys);
    }

    [Theory]
    [InlineData(0)]          // now is not in the future
    [InlineData(-60)]        // in the past
    [InlineData(90 * 24 * 60 + 1)] // more than 90 days
    public void Create_BadValidUntil_FailsOnValidUntil(int minutesFromNow)
    {
        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 100_000m, "Dobra poruka za prodavca.", Now.AddMinutes(minutesFromNow), Now));

        Assert.Equal(["ValidUntil"], error.Errors.Keys);
    }

    [Fact]
    public void Create_EverythingMissing_ReturnsAllErrors()
    {
        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", null, null, null, Now));

        Assert.Equal(["Amount", "Message", "ValidUntil"], error.Errors.Keys.Order());
    }

    [Fact]
    public void PastValidUntil_ShowsAsExpired_AndIsNotActive()
    {
        var offer = NewOffer();

        var later = Now.AddDays(8);

        Assert.Equal(BrokerOfferStatus.Expired, offer.StatusAt(later));
        Assert.False(offer.IsActiveAt(later));
        Assert.Equal(BrokerOfferStatus.Pending, offer.Status); // stored only when replaced
    }

    [Fact]
    public void Withdraw_ActiveOffer_IsWithdrawn()
    {
        var offer = NewOffer();

        offer.Withdraw(Now.AddHours(1));

        Assert.Equal(BrokerOfferStatus.Withdrawn, offer.Status);
        Assert.Equal(Now.AddHours(1), offer.ClosedAt);
    }

    [Fact]
    public void Withdraw_Twice_Conflicts()
    {
        var offer = NewOffer();
        offer.Withdraw(Now);

        Assert.Throws<BrokerOfferConflictException>(() => offer.Withdraw(Now));
    }

    [Fact]
    public void Withdraw_Expired_Conflicts()
    {
        var offer = NewOffer();

        Assert.Throws<BrokerOfferConflictException>(() => offer.Withdraw(Now.AddDays(8)));
    }

    [Fact]
    public void MarkExpired_OnlyAfterTheDate()
    {
        var offer = NewOffer();

        Assert.Throws<BrokerOfferConflictException>(() => offer.MarkExpired(Now));
        offer.MarkExpired(Now.AddDays(8));
        Assert.Equal(BrokerOfferStatus.Expired, offer.Status);
    }

    [Fact]
    public void Create_KeepsTheBrokerName()
    {
        var offer = BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "  Marko Marković ", 100_000m, "Dobra poruka za prodavca.", Now.AddDays(1), Now);

        Assert.Equal("Marko Marković", offer.BrokerName);
    }

    [Fact]
    public void Accept_ActiveOffer_IsAccepted()
    {
        var offer = NewOffer();

        offer.Accept(Now.AddHours(1));

        Assert.Equal(BrokerOfferStatus.Accepted, offer.Status);
        Assert.Equal(Now.AddHours(1), offer.ClosedAt);
    }

    [Fact]
    public void Accept_ExpiredOrWithdrawn_Conflicts()
    {
        var expired = NewOffer();
        var withdrawn = NewOffer();
        withdrawn.Withdraw(Now);

        Assert.Throws<BrokerOfferConflictException>(() => expired.Accept(Now.AddDays(8)));
        Assert.Throws<BrokerOfferConflictException>(() => withdrawn.Accept(Now));
    }

    [Fact]
    public void CloseBecauseAnotherWasChosen_RejectsActive_ExpiresOld_LeavesClosed()
    {
        var active = NewOffer();
        var old = BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 150_000m, "Dobra poruka za prodavca.", Now.AddDays(1), Now);
        var withdrawn = NewOffer();
        withdrawn.Withdraw(Now);
        var later = Now.AddDays(2);

        active.CloseBecauseAnotherWasChosen(later);
        old.CloseBecauseAnotherWasChosen(later);
        withdrawn.CloseBecauseAnotherWasChosen(later);

        Assert.Equal(BrokerOfferStatus.Rejected, active.Status);
        Assert.Equal(BrokerOfferStatus.Expired, old.Status);
        Assert.Equal(BrokerOfferStatus.Withdrawn, withdrawn.Status);
        Assert.Equal(Now, withdrawn.ClosedAt);
    }

    [Fact]
    public void ChooseBroker_OnlyOnce()
    {
        var property = OpenProperty.Create(Guid.NewGuid(), Guid.NewGuid(), "Stan", "Beograd", Now);
        var offerId = Guid.NewGuid();

        Assert.True(property.IsAcceptingOffers);
        property.ChooseBroker(offerId, "seller@test.local", Now);

        Assert.False(property.IsAcceptingOffers);
        Assert.Equal(offerId, property.ChosenOfferId);
        Assert.Equal("seller@test.local", property.SellerEmail);
        Assert.Equal(Now, property.BrokerChosenAt);
        Assert.Throws<BrokerOfferConflictException>(() => property.ChooseBroker(Guid.NewGuid(), "seller@test.local", Now));
    }

    private static BrokerOffer NewOffer() =>
        BrokerOffer.Create(Guid.NewGuid(), Guid.NewGuid(), "Test Broker", 150_000m, "Dobra poruka za prodavca.", Now.AddDays(7), Now);
}
