using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal static class EventReadQueryHelpers
{
    public const string LikeEscapeCharacter = "\\";

    public static IQueryable<EventEntity> ApplyEffectiveStatusFilter(
        this IQueryable<EventEntity> query,
        EventStatus status,
        DateTimeOffset utcNow)
    {
        return status switch
        {
            EventStatus.Open => query.Where(e => e.Status == EventStatus.Open && e.AcceptUntilUtc > utcNow),
            EventStatus.AwaitingResult => query.Where(e =>
                e.Status == EventStatus.AwaitingResult ||
                (e.Status == EventStatus.Open && e.AcceptUntilUtc <= utcNow)),
            _ => query.Where(e => e.Status == status)
        };
    }

    public static IQueryable<PredictionEntity> ApplyEffectiveEventStatusFilter(
        this IQueryable<PredictionEntity> query,
        EventStatus status,
        DateTimeOffset utcNow)
    {
        return status switch
        {
            EventStatus.Open => query.Where(p =>
                p.Event!.Status == EventStatus.Open && p.Event.AcceptUntilUtc > utcNow),
            EventStatus.AwaitingResult => query.Where(p =>
                p.Event!.Status == EventStatus.AwaitingResult ||
                (p.Event.Status == EventStatus.Open && p.Event.AcceptUntilUtc <= utcNow)),
            _ => query.Where(p => p.Event!.Status == status)
        };
    }

    public static EventStatus ComputeEffectiveStatus(
        EventStatus persistedStatus,
        DateTimeOffset acceptUntilUtc,
        DateTimeOffset utcNow)
    {
        return persistedStatus == EventStatus.Open && utcNow >= acceptUntilUtc
            ? EventStatus.AwaitingResult
            : persistedStatus;
    }

    public static string EscapeLikePattern(string raw)
    {
        return raw
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }

    public static string BuildProofUrl(string shortCode)
    {
        return $"/p/{shortCode}";
    }

    public static CancellationQuoteReadModel? BuildCancellationQuote(
        long stakeAmount,
        decimal coefficient,
        bool? isWin)
    {
        if (stakeAmount <= 0 || isWin.HasValue)
        {
            return null;
        }

        var quote = PredictionPricing.QuoteCancellation(Points.FromTrusted(stakeAmount), coefficient);
        return new CancellationQuoteReadModel(quote.Coefficient, quote.DeductionPercent, quote.RefundAmount.Value);
    }

    public static ResolutionReadModel? MapResolution(EventResolutionEntity? resolution)
    {
        return resolution is null
            ? null
            : MapResolution(
                resolution.WinningOutcomeId,
                resolution.FactSummary,
                resolution.SourceUrl,
                resolution.ResolvedAtUtc);
    }

    public static ResolutionReadModel MapResolution(
        Guid winningOutcomeId,
        string factSummary,
        string? sourceUrl,
        DateTimeOffset resolvedAtUtc)
    {
        return new ResolutionReadModel(
            new OutcomeId(winningOutcomeId),
            factSummary,
            sourceUrl,
            resolvedAtUtc);
    }
}
