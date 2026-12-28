using Microsoft.EntityFrameworkCore;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Outbox;

internal sealed class OutboxMessageRepository(SporimDbContext dbContext) : IOutboxMessageRepository
{
    private const int DefaultBatchSize = 50;
    private const int MaxBatchSize = 500;
    private const int MaxLastErrorLength = 2000;

    public async Task<IReadOnlyList<OutboxMessageEntity>> GetPendingBatchAsync(
        int batchSize = DefaultBatchSize,
        int maxAttempts = 5,
        CancellationToken cancellationToken = default)
    {
        var normalizedBatchSize = batchSize < 1 ? DefaultBatchSize : Math.Min(batchSize, MaxBatchSize);
        var normalizedMaxAttempts = maxAttempts < 1 ? 1 : maxAttempts;

        var items = await dbContext.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && m.Attempts < normalizedMaxAttempts)
            .OrderBy(m => m.OccurredAtUtc)
            .Take(normalizedBatchSize)
            .ToListAsync(cancellationToken);

        return items.AsReadOnly();
    }

    public async Task MarkProcessedAsync(
        Guid messageId,
        DateTimeOffset processedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var message = await dbContext.OutboxMessages.FindAsync([messageId], cancellationToken);
        if (message is null)
        {
            return;
        }

        message.ProcessedAtUtc = processedAtUtc.ToUniversalTime();
        message.LastError = null;
    }

    public async Task MarkFailedAsync(
        Guid messageId,
        string error,
        CancellationToken cancellationToken = default)
    {
        var message = await dbContext.OutboxMessages.FindAsync([messageId], cancellationToken);
        if (message is null)
        {
            return;
        }

        message.Attempts++;
        var trimmed = string.IsNullOrWhiteSpace(error) ? "Unknown error" : error.Trim();
        message.LastError = trimmed.Length <= MaxLastErrorLength
            ? trimmed
            : trimmed[..MaxLastErrorLength];
    }
}
