using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Infrastructure.Persistence.Mappers;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class PredictionSettlementRepository(SporimDbContext dbContext) : IPredictionSettlementRepository
{
    public async Task<IReadOnlySet<PredictionId>> GetSettledPredictionIdsByEventAsync(
        EventId eventId,
        CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.PredictionSettlements
            .AsNoTracking()
            .Where(s => s.EventId == eventId.Value)
            .Select(s => s.PredictionId)
            .ToListAsync(cancellationToken);

        return ids.Select(id => new PredictionId(id)).ToHashSet();
    }

    public async Task<IReadOnlyList<SettledPredictionSample>> ListSettledSamplesByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.PredictionSettlements
            .AsNoTracking()
            .Where(s => s.UserId == userId.Value)
            .Select(s => new
            {
                s.PredictionId,
                s.IsWin,
                s.SettledAtUtc,
                EstimatedProbability = s.Prediction != null ? s.Prediction.EstimatedProbability : null
            })
            .ToListAsync(cancellationToken);

        return rows.Select(r =>
        {
            EstimatedProbability? probability = null;
            if (r.EstimatedProbability.HasValue)
            {
                var probResult = EstimatedProbability.Create(r.EstimatedProbability.Value);
                if (probResult.IsSuccess)
                {
                    probability = probResult.Value;
                }
            }

            return new SettledPredictionSample(
                new PredictionId(r.PredictionId),
                r.IsWin,
                probability,
                r.SettledAtUtc);
        }).ToList().AsReadOnly();
    }

    public async Task AddRangeAsync(
        IReadOnlyCollection<PredictionSettlement> settlements,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settlements);

        if (settlements.Count == 0)
        {
            return;
        }

        var entities = settlements.Select(PredictionSettlementMapper.ToEntity).ToList();
        await dbContext.PredictionSettlements.AddRangeAsync(entities, cancellationToken);
    }
}
