using System.Net.Mail;
using Notification.Core.Exceptions;

namespace Notification.Core.Entities;

/// <summary>An email to one recipient. <see cref="Create"/> checks the rules, so every instance is valid.</summary>
public sealed class EmailMessage
{
    /// <summary>Longest allowed subject.</summary>
    public const int MaxSubjectLength = 200;

    /// <summary>Longest allowed plain text body.</summary>
    public const int MaxBodyLength = 50_000;

    private EmailMessage(string to, string subject, string body)
    {
        To = to;
        Subject = subject;
        Body = body;
    }

    /// <summary>Recipient address, e.g. <c>ana@example.com</c>.</summary>
    public string To { get; }

    /// <summary>One line subject.</summary>
    public string Subject { get; }

    /// <summary>Plain text body.</summary>
    public string Body { get; }

    /// <summary>Checks the rules and creates the message.</summary>
    /// <exception cref="BusinessRuleViolationException">One or more rules are broken.</exception>
    public static EmailMessage Create(string to, string subject, string body)
    {
        var errors = new Dictionary<string, string[]>();
        var trimmedTo = to?.Trim() ?? string.Empty;
        var trimmedSubject = subject?.Trim() ?? string.Empty;

        // MailAddress also accepts "Name <a@b.c>"; only a bare address is allowed here.
        if (!MailAddress.TryCreate(trimmedTo, out var address) || address.Address != trimmedTo)
        {
            errors["To"] = ["Enter a valid email address."];
        }

        if (trimmedSubject.Length == 0)
        {
            errors["Subject"] = ["Subject is required."];
        }
        else if (trimmedSubject.Length > MaxSubjectLength)
        {
            errors["Subject"] = [$"Subject can have at most {MaxSubjectLength} characters."];
        }
        else if (trimmedSubject.Contains('\r') || trimmedSubject.Contains('\n'))
        {
            errors["Subject"] = ["Subject must be one line."];
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            errors["Body"] = ["Body is required."];
        }
        else if (body.Length > MaxBodyLength)
        {
            errors["Body"] = [$"Body can have at most {MaxBodyLength} characters."];
        }

        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }

        return new EmailMessage(trimmedTo, trimmedSubject, body);
    }
}
