namespace Notification.App.DTOs;

/// <summary>Request to send one plain text email.</summary>
/// <param name="To">Recipient address.</param>
/// <param name="Subject">One line subject.</param>
/// <param name="Body">Plain text body.</param>
public sealed record SendEmailRequest(string To, string Subject, string Body);
