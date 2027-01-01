using Sales.Api.Services.Auctions;
using Sales.Api.Services.Transactions;

namespace Sales.Api.Services;

/// <summary>Closes auctions, and sends contacts, questions and results, at the start and then every minute.</summary>
public sealed partial class SalesBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<SalesBackgroundService> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), timeProvider);

        do
        {
            await RunAsync<AuctionService>(service => service.CloseEndedAsync(stoppingToken), stoppingToken);
            await RunAsync<TransactionService>(service => service.SendContactsAsync(stoppingToken), stoppingToken);
            await RunAsync<TransactionService>(service => service.SendFollowUpsAsync(stoppingToken), stoppingToken);
            await RunAsync<TransactionService>(service => service.SendResultsAsync(stoppingToken), stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Runs one job with its own database context. A failed job does not stop the others.</summary>
    private async Task RunAsync<TService>(Func<TService, Task> job, CancellationToken stoppingToken)
        where TService : notnull
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await job(scope.ServiceProvider.GetRequiredService<TService>());
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            LogJobFailed(logger, exception, typeof(TService).Name);
        }
    }

    [LoggerMessage(LogLevel.Error, "The job of {ServiceName} failed. The next try is in one minute")]
    private static partial void LogJobFailed(ILogger logger, Exception exception, string serviceName);
}
