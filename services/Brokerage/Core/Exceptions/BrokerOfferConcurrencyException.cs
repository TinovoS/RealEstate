namespace Brokerage.Core.Exceptions;

/// <summary>Someone else changed the offer at the same time (409); load it again and retry.</summary>
public sealed class BrokerOfferConcurrencyException(Exception innerException)
    : Exception("The offer was changed by someone else in the meantime. Load it again and retry.", innerException);
