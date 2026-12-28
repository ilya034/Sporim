using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Repositories;

public interface IPredictionSettlementRepository
{
    Task<IReadOnlySet<PredictionId>> GetSettledPredictionIdsByEventAsync(EventId eventId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SettledPredictionSample>> ListSettledSamplesByUserAsync(UserId userId,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(IReadOnlyCollection<PredictionSettlement> settlements,
        CancellationToken cancellationToken = default);
}
