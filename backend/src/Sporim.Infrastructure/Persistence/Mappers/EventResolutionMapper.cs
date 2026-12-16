using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Resolution;
using Sporim.Domain.Resolution.ValueObjects;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class EventResolutionMapper
{
    public static EventResolutionEntity ToEntity(EventResolution resolution)
    {
        return new EventResolutionEntity
        {
            Id = resolution.Id.Value,
            EventId = resolution.EventId.Value,
            WinningOutcomeId = resolution.WinningOutcomeId.Value,
            FactSummary = resolution.FactSummary.Value,
            SourceUrl = resolution.SourceUrl?.Value.AbsoluteUri,
            ResolvedBy = resolution.ResolvedBy.Value,
            ResolvedAtUtc = resolution.ResolvedAtUtc
        };
    }

    public static EventResolution ToDomain(EventResolutionEntity entity)
    {
        var factSummary = RehydrationGuard.Unwrap(FactSummary.Create(entity.FactSummary), nameof(entity.FactSummary));
        var sourceUrl = RehydrationGuard.Unwrap(ProofSourceUrl.CreateOptional(entity.SourceUrl), nameof(entity.SourceUrl));

        return EventResolution.Rehydrate(
            new ResolutionId(entity.Id),
            new EventId(entity.EventId),
            new OutcomeId(entity.WinningOutcomeId),
            factSummary,
            sourceUrl,
            new UserId(entity.ResolvedBy),
            entity.ResolvedAtUtc);
    }
}
