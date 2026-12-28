using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Services;

namespace Sporim.Api.BackgroundJobs;

public sealed class EventAcceptanceClosingWorker(
    IServiceScopeFactory scopeFactory,
    BackgroundJobsOptions options,
    ILogger<EventAcceptanceClosingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("EventAcceptanceClosingWorker is disabled via BackgroundJobs:Enabled.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.EventClosingIntervalSeconds));
        logger.LogInformation(
            "EventAcceptanceClosingWorker started (interval: {IntervalSeconds}s, batchSize: {BatchSize}).",
            options.EventClosingIntervalSeconds,
            options.EventClosingBatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var closer = scope.ServiceProvider.GetRequiredService<IEventAcceptanceCloser>();
                await closer.CloseExpiredEventsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error in EventAcceptanceClosingWorker iteration.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
