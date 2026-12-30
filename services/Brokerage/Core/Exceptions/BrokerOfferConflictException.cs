namespace Brokerage.Core.Exceptions;

/// <summary>The action is not allowed in the offer's current state (409), e.g. a second active offer.</summary>
public sealed class BrokerOfferConflictException(string message) : Exception(message);
