using Microsoft.EntityFrameworkCore;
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
