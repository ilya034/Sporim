using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Outbox;

public interface IOutboxMessageRepository
{
    Task<IReadOnlyList<OutboxMessageEntity>> GetPendingBatchAsync(
        int batchSize = 50,
        int maxAttempts = 5,
        CancellationToken cancellationToken = default);

    Task MarkProcessedAsync(
        Guid messageId,
        DateTimeOffset processedAtUtc,
        CancellationToken cancellationToken = default);

    Task MarkFailedAsync(
        Guid messageId,
        string error,
        CancellationToken cancellationToken = default);
}
