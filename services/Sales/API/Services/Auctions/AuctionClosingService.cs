namespace Sales.Api.Services.Auctions;

/// <summary>Closes the ended auctions when the service starts, and then every minute.</summary>
public sealed partial class AuctionClosingService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AuctionClosingService> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), timeProvider);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AuctionService>().CloseEndedAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogClosingFailed(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(LogLevel.Error, "Ended auctions are not closed. The next try is in one minute")]
    private static partial void LogClosingFailed(ILogger logger, Exception exception);
}
