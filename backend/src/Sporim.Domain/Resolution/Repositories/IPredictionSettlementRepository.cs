using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Repositories;

public interface IPredictionSettlementRepository
{
    Task<IReadOnlySet<PredictionId>> GetSettledPredictionIdsByEventAsync(EventId eventId,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(IReadOnlyCollection<PredictionSettlement> settlements,
        CancellationToken cancellationToken = default);
}
