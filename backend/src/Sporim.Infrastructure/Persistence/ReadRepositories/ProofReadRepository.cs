using Microsoft.EntityFrameworkCore;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class ProofReadRepository(SporimDbContext dbContext) : IProofReadRepository
{
    public async Task<PublicProofReadModel?> GetByShortCodeAsync(
        string shortCode,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(shortCode))
        {
            return null;
        }

        var normalizedCode = shortCode.Trim();
        var normalizedNow = utcNow.ToUniversalTime();

        var row = await dbContext.Predictions
            .AsNoTracking()
            .Where(p => p.ShortCode == normalizedCode)
            .Select(p => new
            {
                p.ShortCode,
                AuthorUsername = p.User!.Username,
                AuthorDisplayName = p.User.DisplayName,
                AuthorAvatarUrl = p.User.AvatarUrl,
                AuthorRank = p.User.Stats != null ? p.User.Stats.Rank : PlayerRank.Novice,
                AuthorWinRate = p.User.Stats != null ? p.User.Stats.WinRate : 0m,
                EventId = p.Event!.Id,
                EventSlug = p.Event.Slug,
                EventTitle = p.Event.Title,
                EventCategory = p.Event.Category,
                EventStatus = p.Event.Status,
                EventDateUtc = p.Event.EventDateUtc,
                EventAcceptUntilUtc = p.Event.AcceptUntilUtc,
                OutcomeTitle = p.Outcome!.Title,
                p.StakeAmount,
                p.EstimatedProbability,
                p.ThesisText,
                p.CreatedAtUtc,
                p.CanceledAtUtc,
                OgImageUrl = p.ProofMedia != null ? p.ProofMedia.OgImageUrl : null,
                IsWin = p.Settlement != null ? (bool?)p.Settlement.IsWin : null,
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
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var effectiveStatus = EventReadQueryHelpers.ComputeEffectiveStatus(
            row.EventStatus,
            row.EventAcceptUntilUtc,
            normalizedNow);

        var resolution = row.Resolution is null
            ? null
            : EventReadQueryHelpers.MapResolution(
                row.Resolution.WinningOutcomeId,
                row.Resolution.FactSummary,
                row.Resolution.SourceUrl,
                row.Resolution.ResolvedAtUtc);

        return new PublicProofReadModel(
            row.ShortCode,
            new ProofAuthorReadModel(
                row.AuthorUsername,
                row.AuthorDisplayName,
                row.AuthorAvatarUrl,
                row.AuthorRank,
                row.AuthorWinRate),
            new ProofEventReadModel(
                new EventId(row.EventId),
                row.EventSlug,
                row.EventTitle,
                row.EventCategory,
                effectiveStatus,
                row.EventDateUtc),
            row.OutcomeTitle,
            row.StakeAmount,
            row.EstimatedProbability,
            row.ThesisText,
            row.CreatedAtUtc,
            row.OgImageUrl,
            resolution,
            row.IsWin,
            row.CanceledAtUtc);
    }
}
