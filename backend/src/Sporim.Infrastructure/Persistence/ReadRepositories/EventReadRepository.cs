using Microsoft.EntityFrameworkCore;
using Sporim.Application.Common.Pagination;
using Sporim.Application.Features.Events.Queries;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal sealed class EventReadRepository(SporimDbContext dbContext) : IEventReadRepository
{
    private const int DescriptionSnippetLength = 220;

    private static readonly EventStatus[] PublicStatuses =
    [
        EventStatus.Open,
        EventStatus.AwaitingResult,
        EventStatus.Resolved,
        EventStatus.Canceled
    ];

    public async Task<PagedResult<EventCardReadModel>> GetCatalogAsync(
        EventCatalogFilter filter,
        UserId? currentUserId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var normalizedNow = utcNow.ToUniversalTime();
        var pagination = filter.Pagination.Normalize();

        var query = dbContext.Events
            .AsNoTracking()
            .Where(e => PublicStatuses.Contains(e.Status));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var escapedSearch = EventReadQueryHelpers.EscapeLikePattern(filter.Search.Trim());
            var pattern = $"%{escapedSearch}%";
            query = query.Where(e =>
                EF.Functions.ILike(e.Title, pattern, EventReadQueryHelpers.LikeEscapeCharacter) ||
                EF.Functions.ILike(e.Description, pattern, EventReadQueryHelpers.LikeEscapeCharacter));
        }

        if (filter.Category.HasValue)
        {
            query = query.Where(e => e.Category == filter.Category.Value);
        }

        if (filter.OnlyActive)
        {
            query = query.Where(e => e.Status == EventStatus.Open && e.AcceptUntilUtc > normalizedNow);
        }
        else if (filter.Status.HasValue)
        {
            query = query.ApplyEffectiveStatusFilter(filter.Status.Value, normalizedNow);
        }

        var total = await query.CountAsync(cancellationToken);
        if (total == 0)
        {
            return new PagedResult<EventCardReadModel>([], 0, pagination.Page, pagination.PageSize);
        }

        var events = await query
            .OrderByDescending(e => e.Status == EventStatus.Open && e.AcceptUntilUtc > normalizedNow)
            .ThenBy(e => e.AcceptUntilUtc)
            .ThenByDescending(e => e.CreatedAtUtc)
            .Skip(pagination.Offset)
            .Take(pagination.PageSize)
            .Select(e => new
            {
                e.Id,
                e.Slug,
                e.Category,
                e.Title,
                e.Description,
                e.Status,
                e.EventDateUtc,
                e.AcceptUntilUtc,
                Outcomes = e.Outcomes
                    .OrderBy(o => o.SortOrder)
                    .Select(o => new OutcomeProjection(o.Id, o.Code, o.Title, o.SortOrder))
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var eventIds = events.Select(e => e.Id).ToList();
        var countsByEvent = await LoadOutcomeCountsAsync(eventIds, cancellationToken);
        var myPredictionsByEvent = currentUserId.HasValue
            ? await LoadUserPredictionsAsync(currentUserId.Value, eventIds, cancellationToken)
            : [];

        var items = events
            .Select(e =>
            {
                var outcomeCounts = countsByEvent.GetValueOrDefault(e.Id);
                var participantsCount = outcomeCounts?.Values.Sum() ?? 0;
                var outcomes = MapOutcomes(e.Outcomes, outcomeCounts, participantsCount);

                return new EventCardReadModel(
                    new EventId(e.Id),
                    e.Slug,
                    e.Category,
                    e.Title,
                    BuildSnippet(e.Description),
                    EventReadQueryHelpers.ComputeEffectiveStatus(e.Status, e.AcceptUntilUtc, normalizedNow),
                    e.EventDateUtc,
                    e.AcceptUntilUtc,
                    participantsCount,
                    outcomes,
                    myPredictionsByEvent.GetValueOrDefault(e.Id)?.FirstOrDefault());
            })
            .ToList()
            .AsReadOnly();

        return new PagedResult<EventCardReadModel>(items, total, pagination.Page, pagination.PageSize);
    }

    public async Task<EventDetailsReadModel?> GetDetailsByIdAsync(
        EventId eventId,
        UserId? currentUserId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var normalizedNow = utcNow.ToUniversalTime();

        var entity = await dbContext.Events
            .AsNoTracking()
            .Include(e => e.Outcomes)
            .Include(e => e.Resolution)
            .FirstOrDefaultAsync(e => e.Id == eventId.Value, cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var countsByEvent = await LoadOutcomeCountsAsync([entity.Id], cancellationToken);
        var myPredictionsByEvent = currentUserId.HasValue
            ? await LoadUserPredictionsAsync(currentUserId.Value, [entity.Id], cancellationToken)
            : [];

        var myPredictions = myPredictionsByEvent.GetValueOrDefault(entity.Id) ?? [];

        return MapDetails(
            entity,
            normalizedNow,
            countsByEvent.GetValueOrDefault(entity.Id),
            myPredictions);
    }

    public async Task<IReadOnlyList<EventDetailsReadModel>> ListForModerationAsync(
        EventStatus? status,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var normalizedNow = utcNow.ToUniversalTime();

        IQueryable<EventEntity> query = dbContext.Events
            .AsNoTracking()
            .Include(e => e.Outcomes)
            .Include(e => e.Resolution);

        if (status.HasValue)
        {
            query = query.ApplyEffectiveStatusFilter(status.Value, normalizedNow);
        }

        var events = await query
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (events.Count == 0)
        {
            return [];
        }

        var eventIds = events.Select(e => e.Id).ToList();
        var countsByEvent = await LoadOutcomeCountsAsync(eventIds, cancellationToken);

        return events
            .Select(e => MapDetails(e, normalizedNow, countsByEvent.GetValueOrDefault(e.Id), []))
            .ToList()
            .AsReadOnly();
    }

    private async Task<Dictionary<Guid, Dictionary<Guid, int>>> LoadOutcomeCountsAsync(
        IReadOnlyCollection<Guid> eventIds,
        CancellationToken cancellationToken)
    {
        var activeRows = await dbContext.Predictions
            .AsNoTracking()
            .Where(p => eventIds.Contains(p.EventId) && p.CanceledAtUtc == null)
            .Select(p => new { p.EventId, p.UserId, p.OutcomeId, p.CreatedAtUtc, p.Id })
            .ToListAsync(cancellationToken);

        var latestByUserPerEvent = activeRows
            .GroupBy(p => (p.EventId, p.UserId))
            .Select(g => g
                .OrderByDescending(p => p.CreatedAtUtc)
                .ThenByDescending(p => p.Id)
                .First());

        var result = new Dictionary<Guid, Dictionary<Guid, int>>();
        foreach (var row in latestByUserPerEvent)
        {
            if (!result.TryGetValue(row.EventId, out var outcomeCounts))
            {
                outcomeCounts = [];
                result[row.EventId] = outcomeCounts;
            }

            outcomeCounts[row.OutcomeId] = outcomeCounts.GetValueOrDefault(row.OutcomeId) + 1;
        }

        return result;
    }

    private async Task<Dictionary<Guid, IReadOnlyList<UserPredictionSummaryReadModel>>> LoadUserPredictionsAsync(
        UserId userId,
        IReadOnlyCollection<Guid> eventIds,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.Predictions
            .AsNoTracking()
            .Where(p => p.UserId == userId.Value && eventIds.Contains(p.EventId))
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new
            {
                p.EventId,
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
                PayoutAmount = p.Settlement != null ? (long?)p.Settlement.PayoutAmount : null
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.EventId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<UserPredictionSummaryReadModel>)g.Select(r => new UserPredictionSummaryReadModel(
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
                    r.Coefficient)).ToList().AsReadOnly());
    }

    private static EventDetailsReadModel MapDetails(
        EventEntity entity,
        DateTimeOffset utcNow,
        Dictionary<Guid, int>? outcomeCounts,
        IReadOnlyList<UserPredictionSummaryReadModel> myPredictions)
    {
        var participantsCount = outcomeCounts?.Values.Sum() ?? 0;
        var outcomes = MapOutcomes(
            entity.Outcomes.Select(o => new OutcomeProjection(o.Id, o.Code, o.Title, o.SortOrder)),
            outcomeCounts,
            participantsCount);
        var resolution = EventReadQueryHelpers.MapResolution(entity.Resolution);

        return new EventDetailsReadModel(
            new EventId(entity.Id),
            entity.Slug,
            entity.Category,
            entity.Title,
            entity.Description,
            entity.ResolutionRules,
            EventReadQueryHelpers.ComputeEffectiveStatus(entity.Status, entity.AcceptUntilUtc, utcNow),
            entity.EventDateUtc,
            entity.AcceptUntilUtc,
            participantsCount,
            outcomes,
            myPredictions.FirstOrDefault(),
            myPredictions,
            resolution,
            entity.ModeratorComment);
    }

    private static IReadOnlyList<OutcomeReadModel> MapOutcomes(
        IEnumerable<OutcomeProjection> outcomes,
        Dictionary<Guid, int>? outcomeCounts,
        int participantsCount)
    {
        var orderedOutcomes = outcomes
            .OrderBy(o => o.SortOrder)
            .ToList();

        return orderedOutcomes
            .Select(o =>
            {
                double? consensus = null;
                if (participantsCount > 0)
                {
                    var count = outcomeCounts?.GetValueOrDefault(o.Id, 0) ?? 0;
                    consensus = Math.Round(count * 100.0 / participantsCount, 1, MidpointRounding.AwayFromZero);
                }

                var coefficient = PredictionPricing.CalculateOutcomeCoefficient(consensus, orderedOutcomes.Count);

                return new OutcomeReadModel(
                    new OutcomeId(o.Id),
                    o.Code,
                    o.Title,
                    o.SortOrder,
                    consensus,
                    coefficient);
            })
            .ToList()
            .AsReadOnly();
    }

    private static string BuildSnippet(string description)
    {
        if (description.Length <= DescriptionSnippetLength)
        {
            return description;
        }

        return string.Concat(description.AsSpan(0, DescriptionSnippetLength - 1).TrimEnd(), "…");
    }
}
