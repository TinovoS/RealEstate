using Brokerage.Core.Enums;
using Brokerage.Core.Exceptions;

namespace Brokerage.Core.Entities;

/// <summary>
/// A broker's offer to the seller (BR-2): how much the broker expects to get for the property, a message and
/// how long the offer is valid. A broker has at most one active (<see cref="BrokerOfferStatus.Pending"/>,
/// not expired) offer per property.
/// </summary>
public sealed class BrokerOffer
{
    /// <summary>Highest amount, the same as the highest price in the Property service.</summary>
    public const decimal MaxAmount = 1_000_000_000m;

    public const int MinMessageLength = 10;

    public const int MaxMessageLength = 2000;

    /// <summary>Longest broker name kept with the offer.</summary>
    public const int MaxBrokerNameLength = 200;

    /// <summary>An offer is valid for at most this many days.</summary>
    public const int MaxValidDays = 90;

    private BrokerOffer()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>The property (<see cref="OpenProperty.PropertyId"/>).</summary>
    public Guid PropertyId { get; private set; }

    public Guid BrokerId { get; private set; }

    /// <summary>The broker's name from the token when the offer was sent, so the seller sees who it is from.</summary>
    public string BrokerName { get; private set; } = string.Empty;

    /// <summary>The price (EUR) the broker expects to get for the seller; becomes the agreed price in BR-4.</summary>
    public decimal Amount { get; private set; }

    public string Message { get; private set; } = string.Empty;

    /// <summary>After this moment the seller can no longer accept the offer.</summary>
    public DateTimeOffset ValidUntil { get; private set; }

    /// <summary>The stored status; use <see cref="StatusAt"/>, which also knows about expiry.</summary>
    public BrokerOfferStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the offer stopped being active (withdrawn, accepted, rejected or replaced after it expired).</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Makes a new pending offer.</summary>
    /// <exception cref="BusinessRuleViolationException">Errors by field (<c>Amount</c>, <c>Message</c>, <c>ValidUntil</c>).</exception>
    public static BrokerOffer Create(
        Guid propertyId, Guid brokerId, string? brokerName, decimal? amount, string? message, DateTimeOffset? validUntil, DateTimeOffset now)
    {
        var errors = Validate(amount, message, validUntil, now);

        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }

        return new BrokerOffer
        {
            Id = Guid.CreateVersion7(now),
            PropertyId = propertyId,
            BrokerId = brokerId,
            BrokerName = CutName(brokerName),
            Amount = amount!.Value,
            Message = message!.Trim(),
            ValidUntil = validUntil!.Value.ToUniversalTime(),
            Status = BrokerOfferStatus.Pending,
            CreatedAt = now,
        };
    }

    /// <summary>The rules for a new offer; empty when everything is fine.</summary>
    public static Dictionary<string, string[]> Validate(decimal? amount, string? message, DateTimeOffset? validUntil, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string[]>();
        var text = message?.Trim() ?? string.Empty;

        if (amount is null)
        {
            errors["Amount"] = ["Amount is required."];
        }
        else if (amount <= 0 || amount > MaxAmount)
        {
            errors["Amount"] = [$"Amount must be greater than 0 and at most {MaxAmount:0}."];
        }
        else if (decimal.Round(amount.Value, 2) != amount.Value)
        {
            errors["Amount"] = ["Amount can have at most 2 decimals."];
        }

        if (text.Length is < MinMessageLength or > MaxMessageLength)
        {
            errors["Message"] = [$"Message must have between {MinMessageLength} and {MaxMessageLength} characters."];
        }

        if (validUntil is null)
        {
            errors["ValidUntil"] = ["ValidUntil is required."];
        }
        else if (validUntil <= now || validUntil > now.AddDays(MaxValidDays))
        {
            errors["ValidUntil"] = [$"ValidUntil must be in the future and at most {MaxValidDays} days from now."];
        }

        return errors;
    }

    public bool IsMadeBy(Guid brokerId) => BrokerId == brokerId;

    /// <summary>Pending whose validity date has passed.</summary>
    public bool IsExpiredAt(DateTimeOffset now) => Status == BrokerOfferStatus.Pending && ValidUntil <= now;

    /// <summary>Pending and still valid: the seller can accept it, and the broker cannot send another one.</summary>
    public bool IsActiveAt(DateTimeOffset now) => Status == BrokerOfferStatus.Pending && ValidUntil > now;

    /// <summary>The status as people see it: a pending offer past its date is <see cref="BrokerOfferStatus.Expired"/>.</summary>
    public BrokerOfferStatus StatusAt(DateTimeOffset now) => IsExpiredAt(now) ? BrokerOfferStatus.Expired : Status;

    /// <summary>The broker takes the offer back. Only an active offer.</summary>
    /// <exception cref="BrokerOfferConflictException">The offer is not active.</exception>
    public void Withdraw(DateTimeOffset now)
    {
        if (!IsActiveAt(now))
        {
            throw new BrokerOfferConflictException($"Only an active offer can be withdrawn; this one is {StatusAt(now)}.");
        }

        Close(BrokerOfferStatus.Withdrawn, now);
    }

    /// <summary>The seller chose this offer (BR-3). Only an active offer.</summary>
    /// <exception cref="BrokerOfferConflictException">The offer is not active.</exception>
    public void Accept(DateTimeOffset now)
    {
        if (!IsActiveAt(now))
        {
            throw new BrokerOfferConflictException($"Only an active offer can be accepted; this one is {StatusAt(now)}.");
        }

        Close(BrokerOfferStatus.Accepted, now);
    }

    /// <summary>
    /// The seller chose another offer: an active offer becomes <see cref="BrokerOfferStatus.Rejected"/>,
    /// a pending one past its date <see cref="BrokerOfferStatus.Expired"/>. Closed offers stay as they are.
    /// </summary>
    public void CloseBecauseAnotherWasChosen(DateTimeOffset now)
    {
        if (IsActiveAt(now))
        {
            Close(BrokerOfferStatus.Rejected, now);
        }
        else if (IsExpiredAt(now))
        {
            Close(BrokerOfferStatus.Expired, now);
        }
    }

    /// <summary>Stores <see cref="BrokerOfferStatus.Expired"/> for a pending offer past its date, so a new one can take its place.</summary>
    public void MarkExpired(DateTimeOffset now)
    {
        if (!IsExpiredAt(now))
        {
            throw new BrokerOfferConflictException($"The offer has not expired; it is {StatusAt(now)}.");
        }

        Close(BrokerOfferStatus.Expired, now);
    }

    private static string CutName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        return trimmed.Length <= MaxBrokerNameLength ? trimmed : trimmed[..MaxBrokerNameLength];
    }

    private void Close(BrokerOfferStatus status, DateTimeOffset now)
    {
        Status = status;
        ClosedAt = now;
    }
}
