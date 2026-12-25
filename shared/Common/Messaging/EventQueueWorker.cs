using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RealEstate.Common.Messaging;

/// <summary>Reads the event queue of the service and gives each event to its consumer.</summary>
internal sealed partial class EventQueueWorker(
    QueueServiceClient queueServiceClient,
    EventConsumerRegistry consumers,
    IServiceScopeFactory scopeFactory,
    ILogger<EventQueueWorker> logger) : BackgroundService
{
    /// <summary>Waits before each new try. After the last one, the message goes to the error queue.</summary>
    internal static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan HandlingTimeout = TimeSpan.FromMinutes(1);

    private readonly QueueClient queue =
        queueServiceClient.GetQueueClient(EventQueuePublisher.QueueNameFor(consumers.ServiceName));

    private readonly QueueClient errorQueue =
        queueServiceClient.GetQueueClient($"{EventQueuePublisher.QueueNameFor(consumers.ServiceName)}-error");

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await queue.CreateIfNotExistsAsync(cancellationToken: stoppingToken);

                while (await HandleNextAsync(stoppingToken))
                {
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogQueueNotAvailable(logger, exception, queue.Name);
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    /// <summary>Handles one message. Returns false when the queue is empty.</summary>
    internal async Task<bool> HandleNextAsync(CancellationToken cancellationToken)
    {
        QueueMessage? message = await queue.ReceiveMessageAsync(HandlingTimeout, cancellationToken);

        if (message is null)
        {
            return false;
        }

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await consumers.DispatchAsync(scope.ServiceProvider, message.MessageText, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            await RetryLaterAsync(message, exception, cancellationToken);
            return true;
        }

        await queue.DeleteMessageAsync(message.MessageId, message.PopReceipt, cancellationToken);
        return true;
    }

    private async Task RetryLaterAsync(QueueMessage message, Exception exception, CancellationToken cancellationToken)
    {
        if (message.DequeueCount <= RetryDelays.Length)
        {
            LogEventFailed(logger, exception, message.MessageId, queue.Name, message.DequeueCount);
            await queue.UpdateMessageAsync(
                message.MessageId,
                message.PopReceipt,
                visibilityTimeout: RetryDelays[message.DequeueCount - 1],
                cancellationToken: cancellationToken);
            return;
        }

        LogEventMovedToErrorQueue(logger, exception, message.MessageId, errorQueue.Name);
        await errorQueue.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await errorQueue.SendMessageAsync(
            message.MessageText, timeToLive: EventQueuePublisher.NeverExpires, cancellationToken: cancellationToken);
        await queue.DeleteMessageAsync(message.MessageId, message.PopReceipt, cancellationToken);
    }

    [LoggerMessage(LogLevel.Warning, "Event queue {QueueName} is not available")]
    private static partial void LogQueueNotAvailable(ILogger logger, Exception exception, string queueName);

    [LoggerMessage(LogLevel.Warning, "Message {MessageId} from {QueueName} failed on try {Try}")]
    private static partial void LogEventFailed(ILogger logger, Exception exception, string messageId, string queueName, long @try);

    [LoggerMessage(LogLevel.Error, "Message {MessageId} failed on every try and is now in {ErrorQueueName}")]
    private static partial void LogEventMovedToErrorQueue(ILogger logger, Exception exception, string messageId, string errorQueueName);
}
