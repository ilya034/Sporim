using Sporim.Domain.Primitives;

namespace Sporim.Domain.Resolution;

public interface IEventResolutionRepository
{
    Task<EventResolution?> GetByEventIdAsync(EventId eventId, CancellationToken cancellationToken = default);
    Task AddAsync(EventResolution resolution, CancellationToken cancellationToken = default);
}

public interface IPredictionSettlementRepository
{
    Task<IReadOnlySet<PredictionId>> GetSettledPredictionIdsByEventAsync(EventId eventId, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IReadOnlyCollection<PredictionSettlement> settlements, CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
}
