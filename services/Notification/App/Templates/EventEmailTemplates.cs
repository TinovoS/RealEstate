using System.Globalization;
using Notification.App.DTOs;
using RealEstate.Contracts.Events;

namespace Notification.App.Templates;

/// <summary>
/// The emails sent for each event: who gets one, subject and plain text body.
/// Short texts on purpose; change them here, the tests check recipients and key content.
/// </summary>
public sealed class EventEmailTemplates(FrontendLinks links)
{
    private const string Signature = "\n\nRealEstate";

    public IReadOnlyList<SendEmailRequest> For(ContactExchanged e) =>
    [
        new(e.BrokerEmail, "A buyer wants to get in touch",
            $"A buyer is interested in the property you represent.\n\nBuyer: {e.BuyerEmail}\nProperty: {links.Property(e.PropertyId)}{Signature}"),
        new(e.BuyerEmail, "Contact details of the broker",
            $"The broker agreed to exchange contacts with you.\n\nBroker: {e.BrokerEmail}\nProperty: {links.Property(e.PropertyId)}{Signature}"),
    ];

    public IReadOnlyList<SendEmailRequest> For(BrokerContractSigned e)
    {
        var price = e.AgreedPrice.ToString("N2", CultureInfo.InvariantCulture);
        return
        [
            new(e.SellerEmail, "Representation contract signed",
                $"You signed the representation contract with the broker {e.BrokerEmail}.\n\nAgreed price: {price}\nProperty: {links.Property(e.PropertyId)}{Signature}"),
            new(e.BrokerEmail, "Representation contract signed",
                $"You now represent the property of the seller {e.SellerEmail}.\n\nAgreed price: {price}\nProperty: {links.Property(e.PropertyId)}{Signature}"),
        ];
    }

    public IReadOnlyList<SendEmailRequest> For(AuctionClosed e) =>
    [
        new(e.BrokerEmail, "Auction closed",
            $"The auction for your property has ended with {e.BidCount} {(e.BidCount == 1 ? "offer" : "offers")}.\n\nSee the offers: {links.Property(e.PropertyId)}{Signature}"),
    ];

    public IReadOnlyList<SendEmailRequest> For(SaleFollowUpDue e)
    {
        var days = e.Attempt <= 1 ? 7 : 30;
        var text = $"It has been {days} days since the broker and the buyer exchanged contacts.\n\nDid the sale go through? Please answer here: {links.Sale(e.SaleId)}{Signature}";
        return
        [
            new(e.BrokerEmail, "Did the sale go through?", text),
            new(e.BuyerEmail, "Did the sale go through?", text),
        ];
    }

    public IReadOnlyList<SendEmailRequest> For(EmailVerificationRequested e) =>
    [
        new(e.Email, "Your verification code",
            $"Your verification code is {e.Code}.\n\nEnter it in the app to confirm your email address. If you did not create an account, ignore this email.{Signature}"),
    ];
}
