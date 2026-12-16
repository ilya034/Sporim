using Microsoft.EntityFrameworkCore;
using Sporim.Application.Features.Events.Queries;
using Sporim.Application.Features.Predictions.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class PredictionReadRepository(SporimDbContext dbContext) : IPredictionReadRepository
{
    public async Task<IReadOnlyList<UserPredictionHistoryItemReadModel>> ListByUserAsync(
        UserId userId,
        EventStatus? status,
        EventCategory? category,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var normalizedNow = utcNow.ToUniversalTime();

        var query = dbContext.Predictions
            .AsNoTracking()
            .Where(p => p.UserId == userId.Value);

        if (category.HasValue)
        {
            query = query.Where(p => p.Event!.Category == category.Value);
        }

        if (status.HasValue)
        {
            query = query.ApplyEffectiveEventStatusFilter(status.Value, normalizedNow);
        }

        var rows = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new
            {
                p.Id,
                p.ShortCode,
                p.OutcomeId,
                OutcomeTitle = p.Outcome!.Title,
                p.StakeAmount,
                p.Coefficient,
                p.EstimatedProbability,
                p.ThesisText,
                p.CreatedAtUtc,
                p.CanceledAtUtc,
                IsWin = p.Settlement != null ? (bool?)p.Settlement.IsWin : null,
                PayoutAmount = p.Settlement != null ? (long?)p.Settlement.PayoutAmount : null,
                p.EventId,
                EventTitle = p.Event!.Title,
                EventSlug = p.Event.Slug,
                EventCategory = p.Event.Category,
                EventStatus = p.Event.Status,
                EventDateUtc = p.Event.EventDateUtc,
                AcceptUntilUtc = p.Event.AcceptUntilUtc,
                Resolution = p.Event.Resolution == null
                    ? null
                    : new
                    {
                        p.Event.Resolution.WinningOutcomeId,
                        p.Event.Resolution.FactSummary,
                        p.Event.Resolution.SourceUrl,
                        p.Event.Resolution.ResolvedAtUtc
                    }
            })
            .ToListAsync(cancellationToken);

        return rows.Select(r =>
        {
            var effectiveStatus = EventReadQueryHelpers.ComputeEffectiveStatus(
                r.EventStatus,
                r.AcceptUntilUtc,
                normalizedNow);

            var summary = new UserPredictionSummaryReadModel(
                new PredictionId(r.Id),
                r.ShortCode,
                EventReadQueryHelpers.BuildProofUrl(r.ShortCode),
                new OutcomeId(r.OutcomeId),
                r.OutcomeTitle,
                r.StakeAmount,
                r.EstimatedProbability,
                r.ThesisText,
                r.CreatedAtUtc,
                r.IsWin,
                r.PayoutAmount,
                r.CanceledAtUtc,
                EventReadQueryHelpers.BuildCancellationQuote(r.StakeAmount, r.Coefficient, r.IsWin),
                r.Coefficient);

            var resolution = r.Resolution is null
                ? null
                : EventReadQueryHelpers.MapResolution(
                    r.Resolution.WinningOutcomeId,
                    r.Resolution.FactSummary,
                    r.Resolution.SourceUrl,
                    r.Resolution.ResolvedAtUtc);

            return new UserPredictionHistoryItemReadModel(
                summary,
                new EventId(r.EventId),
                r.EventTitle,
                r.EventSlug,
                r.EventCategory,
                effectiveStatus,
                r.EventDateUtc,
                resolution);
        }).ToList().AsReadOnly();
    }
}
