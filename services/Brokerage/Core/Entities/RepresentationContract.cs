using Brokerage.Core.Enums;
using Brokerage.Core.Exceptions;

namespace Brokerage.Core.Entities;

/// <summary>
/// The representation contract: the seller accepted the broker's offer and the broker confirmed it.
/// From then on the broker represents the property at the offer's amount (the agreed price).
/// One contract per property.
/// </summary>
public sealed class RepresentationContract
{
    private RepresentationContract()
    {
    }

    public Guid Id { get; private set; }

    public Guid PropertyId { get; private set; }

    /// <summary>The accepted offer the contract is based on.</summary>
    public Guid OfferId { get; private set; }

    public Guid SellerId { get; private set; }

    /// <summary>From the seller's token when the offer was accepted.</summary>
    public string SellerEmail { get; private set; } = string.Empty;

    public Guid BrokerId { get; private set; }

    /// <summary>From the broker's token when the contract was confirmed.</summary>
    public string BrokerEmail { get; private set; } = string.Empty;

    /// <summary>The offer's amount (EUR); Property shows it as the price once the broker represents the property.</summary>
    public decimal AgreedPrice { get; private set; }

    public DateTimeOffset SignedAt { get; private set; }

    /// <summary>The sale that sold the property; set together with <see cref="SoldAt"/>.</summary>
    public Guid? SaleId { get; private set; }

    /// <summary>When the broker sold the property.</summary>
    public DateTimeOffset? SoldAt { get; private set; }

    /// <summary>When a sale of the property first failed. The broker can still sell it later.</summary>
    public DateTimeOffset? SaleFailedAt { get; private set; }

    /// <summary>True once the broker sold the property.</summary>
    public bool IsSold => SoldAt is not null;

    /// <summary>The broker confirms the accepted offer and the contract is signed.</summary>
    /// <exception cref="BrokerOfferConflictException">The offer is not the one the seller accepted for this property.</exception>
    public static RepresentationContract Sign(OpenProperty property, BrokerOffer offer, string brokerEmail, DateTimeOffset now)
    {
        if (offer.PropertyId != property.PropertyId)
        {
            throw new ArgumentException("The offer is for another property.", nameof(offer));
        }

        if (offer.Status != BrokerOfferStatus.Accepted || property.ChosenOfferId != offer.Id)
        {
            throw new BrokerOfferConflictException($"Only an offer the seller accepted can be confirmed; this one is {offer.StatusAt(now)}.");
        }

        if (string.IsNullOrWhiteSpace(property.SellerEmail) || string.IsNullOrWhiteSpace(brokerEmail))
        {
            throw new InvalidOperationException("Both email addresses are needed for the contract.");
        }

        return new RepresentationContract
        {
            Id = Guid.CreateVersion7(now),
            PropertyId = property.PropertyId,
            OfferId = offer.Id,
            SellerId = property.SellerId,
            SellerEmail = property.SellerEmail,
            BrokerId = offer.BrokerId,
            BrokerEmail = brokerEmail.Trim(),
            AgreedPrice = offer.Amount,
            SignedAt = now,
        };
    }

    /// <summary>Records the sale of the property. Returns false when this sale is already recorded.</summary>
    /// <exception cref="BrokerOfferConflictException">Another sale is already recorded.</exception>
    public bool RecordSale(Guid saleId, DateTimeOffset now)
    {
        if (SaleId == saleId)
        {
            return false;
        }

        EnsureNotSold();
        SaleId = saleId;
        SoldAt = now;
        return true;
    }

    /// <summary>Records a failed sale. Returns false when a failed sale is already recorded.</summary>
    /// <exception cref="BrokerOfferConflictException">The property is already sold.</exception>
    public bool RecordFailedSale(DateTimeOffset now)
    {
        EnsureNotSold();

        if (SaleFailedAt is not null)
        {
            return false;
        }

        SaleFailedAt = now;
        return true;
    }

    /// <summary>The seller or the broker of this contract.</summary>
    public bool IsPartyTo(Guid userId) => SellerId == userId || BrokerId == userId;

    private void EnsureNotSold()
    {
        if (IsSold)
        {
            throw new BrokerOfferConflictException("The property of this contract is already sold.");
        }
    }
}
