using Azure;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

namespace RealEstate.Common.Tests;

/// <summary>Queues in memory, instead of Azure Storage.</summary>
internal sealed class FakeQueueServiceClient : QueueServiceClient
{
    public Dictionary<string, FakeQueueClient> Queues { get; } = [];

    public override QueueClient GetQueueClient(string queueName) =>
        Queues.TryGetValue(queueName, out var queue) ? queue : Queues[queueName] = new FakeQueueClient(queueName);
}

/// <summary>One queue in memory. A message stays first until it is deleted, so a retry comes at once.</summary>
internal sealed class FakeQueueClient(string name) : QueueClient
{
    private readonly List<(string Id, string Text)> messages = [];
    private long dequeueCount;

    public override string Name => name;

    public IReadOnlyList<string> Messages => messages.Select(message => message.Text).ToList();

    public List<TimeSpan> RetryDelays { get; } = [];

    public override Task<Response> CreateIfNotExistsAsync(IDictionary<string, string>? metadata = null, CancellationToken cancellationToken = default) =>
        Task.FromResult<Response>(null!);

    public override Task<Response<SendReceipt>> SendMessageAsync(
        string messageText, TimeSpan? visibilityTimeout = null, TimeSpan? timeToLive = null, CancellationToken cancellationToken = default)
    {
        messages.Add((Guid.NewGuid().ToString(), messageText));
        return Task.FromResult(Response.FromValue<SendReceipt>(null!, null!));
    }

    public override Task<Response<QueueMessage>> ReceiveMessageAsync(TimeSpan? visibilityTimeout = null, CancellationToken cancellationToken = default)
    {
        var message = messages.Count == 0
            ? null
            : QueuesModelFactory.QueueMessage(messages[0].Id, "receipt", messages[0].Text, ++dequeueCount);
        return Task.FromResult(Response.FromValue(message!, null!));
    }

    public override Task<Response<UpdateReceipt>> UpdateMessageAsync(
        string messageId, string popReceipt, string? messageText = null, TimeSpan visibilityTimeout = default, CancellationToken cancellationToken = default)
    {
        RetryDelays.Add(visibilityTimeout);
        return Task.FromResult(Response.FromValue<UpdateReceipt>(null!, null!));
    }

    public override Task<Response> DeleteMessageAsync(string messageId, string popReceipt, CancellationToken cancellationToken = default)
    {
        messages.RemoveAll(message => message.Id == messageId);
        dequeueCount = 0;
        return Task.FromResult<Response>(null!);
    }
}
