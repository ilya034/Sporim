using Sporim.Domain.Events;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class EventMapper
{
    public static EventEntity ToEntity(PredictionEvent predictionEvent)
    {
        return new EventEntity
        {
            Id = predictionEvent.Id.Value,
            Slug = predictionEvent.Slug.Value,
            CreatorId = predictionEvent.CreatorId.Value,
            Category = predictionEvent.Category,
            Title = predictionEvent.Title.Value,
            Description = predictionEvent.Description,
            ResolutionRules = predictionEvent.ResolutionRules,
            Status = predictionEvent.Status,
            EventDateUtc = predictionEvent.Schedule.EventDateUtc,
            AcceptUntilUtc = predictionEvent.Schedule.AcceptUntilUtc,
            ModeratorComment = predictionEvent.ModeratorComment,
            CreatedAtUtc = predictionEvent.CreatedAtUtc,
            Outcomes = predictionEvent.Outcomes.Select(ToEntity).ToList()
        };
    }

    public static EventOutcomeEntity ToEntity(EventOutcome outcome)
    {
        return new EventOutcomeEntity
        {
            Id = outcome.Id.Value,
            EventId = outcome.EventId.Value,
            Code = outcome.Code.Value,
            Title = outcome.Title,
            SortOrder = outcome.SortOrder
        };
    }

    public static void ApplyToEntity(PredictionEvent predictionEvent, EventEntity entity, SporimDbContext dbContext)
    {
        entity.Slug = predictionEvent.Slug.Value;
        entity.Category = predictionEvent.Category;
        entity.Title = predictionEvent.Title.Value;
        entity.Description = predictionEvent.Description;
        entity.ResolutionRules = predictionEvent.ResolutionRules;
        entity.Status = predictionEvent.Status;
        entity.EventDateUtc = predictionEvent.Schedule.EventDateUtc;
        entity.AcceptUntilUtc = predictionEvent.Schedule.AcceptUntilUtc;
        entity.ModeratorComment = predictionEvent.ModeratorComment;

        var desiredById = predictionEvent.Outcomes.ToDictionary(o => o.Id.Value);

        var toRemove = entity.Outcomes.Where(existing => !desiredById.ContainsKey(existing.Id)).ToList();
        foreach (var removed in toRemove)
        {
            entity.Outcomes.Remove(removed);
            dbContext.EventOutcomes.Remove(removed);
        }

        var existingById = entity.Outcomes.ToDictionary(o => o.Id);
        foreach (var outcome in predictionEvent.Outcomes)
        {
            if (existingById.TryGetValue(outcome.Id.Value, out var existing))
            {
                existing.Code = outcome.Code.Value;
                existing.Title = outcome.Title;
                existing.SortOrder = outcome.SortOrder;
            }
            else
            {
                var added = ToEntity(outcome);
                entity.Outcomes.Add(added);
                dbContext.EventOutcomes.Add(added);
            }
        }
    }

    public static PredictionEvent ToDomain(EventEntity entity)
    {
        var slug = RehydrationGuard.Unwrap(EventSlug.Create(entity.Slug), nameof(entity.Slug));
        var title = RehydrationGuard.Unwrap(EventTitle.Create(entity.Title), nameof(entity.Title));
        var schedule = RehydrationGuard.Unwrap(
            EventSchedule.Create(entity.EventDateUtc, entity.AcceptUntilUtc),
            nameof(entity.AcceptUntilUtc));
        var outcomes = entity.Outcomes
            .OrderBy(o => o.SortOrder)
            .Select(o => EventOutcome.Rehydrate(
                new OutcomeId(o.Id),
                new EventId(o.EventId),
                RehydrationGuard.Unwrap(OutcomeCode.Create(o.Code), nameof(o.Code)),
                o.Title,
                o.SortOrder))
            .ToList();

        return PredictionEvent.Rehydrate(
            new EventId(entity.Id),
            slug,
            new UserId(entity.CreatorId),
            entity.Category,
            title,
            entity.Description,
            entity.ResolutionRules,
            entity.Status,
            schedule,
            outcomes,
            entity.CreatedAtUtc,
            entity.ModeratorComment);
    }
}
