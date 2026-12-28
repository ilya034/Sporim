using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Services;

namespace Sporim.Api.BackgroundJobs;

public sealed class OutboxProcessorWorker(
    IServiceScopeFactory scopeFactory,
    BackgroundJobsOptions options,
    ILogger<OutboxProcessorWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("OutboxProcessorWorker is disabled via BackgroundJobs:Enabled.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.OutboxPollingIntervalSeconds));
        logger.LogInformation(
            "OutboxProcessorWorker started (interval: {IntervalSeconds}s, batchSize: {BatchSize}, maxAttempts: {MaxAttempts}).",
            options.OutboxPollingIntervalSeconds,
            options.OutboxBatchSize,
            options.OutboxMaxAttempts);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
                await processor.ProcessPendingBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error in OutboxProcessorWorker iteration.");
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
