using Notification.Core.Entities;
using Notification.Core.Interfaces;

namespace Notification.Tests;

/// <summary>Keeps sent messages in memory, or throws the given exception.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    /// <summary>Queues on a port nothing listens on, so the tests never read real queues.</summary>
    public const string UnreachableStorage = "DefaultEndpointsProtocol=http;AccountName=test;AccountKey=dGVzdA==;QueueEndpoint=http://127.0.0.1:1/test";

    public List<EmailMessage> Sent { get; } = [];

    public Exception? FailWith { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}
