namespace Notification.Core.Exceptions;

/// <summary>The mail server could not be reached or refused the message (503).</summary>
public sealed class EmailDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException);
