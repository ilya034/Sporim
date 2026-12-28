using Microsoft.Extensions.Logging;
using Sporim.Application.Abstractions.Data;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.Primitives;
using Sporim.Infrastructure.Options;

namespace Sporim.Infrastructure.Services;

public interface IEventAcceptanceCloser
{
    Task<int> CloseExpiredEventsAsync(CancellationToken cancellationToken = default);
}

internal sealed class EventAcceptanceCloser(
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    BackgroundJobsOptions options,
    ILogger<EventAcceptanceCloser> logger) : IEventAcceptanceCloser
{
    public async Task<int> CloseExpiredEventsAsync(CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;
        var expiredEvents = await eventRepository.ListOpenWithExpiredDeadlineAsync(
            now,
            options.EventClosingBatchSize,
            cancellationToken);

        if (expiredEvents.Count == 0)
        {
            return 0;
        }

        var closedCount = 0;

        foreach (var predictionEvent in expiredEvents)
        {
            var closeResult = predictionEvent.CloseAcceptance(now);
            if (closeResult.IsSuccess)
            {
                closedCount++;
            }
            else
            {
                logger.LogWarning(
                    "Unable to close acceptance for event {EventId}: {Error}",
                    predictionEvent.Id,
                    closeResult.Error?.Message);
            }
        }

        if (closedCount > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "EventAcceptanceCloser: closed prediction acceptance for {Count} expired event(s).",
                closedCount);
        }

        return closedCount;
    }
}
