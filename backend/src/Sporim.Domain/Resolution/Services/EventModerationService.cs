using System.Text.Json;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Resolution.Services;

public sealed class EventModerationService
{
    public Result<(PredictionEvent Event, AuditLog AuditLog)> CreateDraft(
        User actor,
        EventId eventId,
        EventSlug slug,
        EventCategory category,
        EventTitle title,
        string description,
        string resolutionRules,
        EventSchedule schedule,
        IReadOnlyCollection<OutcomeDraft> outcomes,
        DateTimeOffset utcNow)
    {
        var authCheck = EnsureModerator(actor);
        if (authCheck.IsFailure)
        {
            return Result<(PredictionEvent Event, AuditLog AuditLog)>.Failure(authCheck.Error!);
        }

        var draftResult = PredictionEvent.CreateDraft(
            eventId,
            slug,
            actor.Id,
            category,
            title,
            description,
            resolutionRules,
            schedule,
            outcomes,
            utcNow);

        if (draftResult.IsFailure)
        {
            return Result<(PredictionEvent Event, AuditLog AuditLog)>.Failure(draftResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            slug = draftResult.Value.Slug.Value,
            category = draftResult.Value.Category.ToString(),
            title = draftResult.Value.Title.Value
        });

        var auditResult = AuditLog.Create(
            actor.Id,
            AuditAction.EventDraftCreated,
            "event",
            draftResult.Value.Id.Value,
            detailsJson,
            utcNow);

        return auditResult.IsFailure
            ? Result<(PredictionEvent Event, AuditLog AuditLog)>.Failure(auditResult.Error!)
            : Result<(PredictionEvent Event, AuditLog AuditLog)>.Success((draftResult.Value, auditResult.Value));
    }

    public Result<AuditLog> UpdateDraft(
        PredictionEvent predictionEvent,
        User actor,
        EventTitle title,
        EventCategory category,
        string description,
        string resolutionRules,
        EventSchedule schedule,
        DateTimeOffset utcNow,
        IReadOnlyCollection<OutcomeDraft>? outcomes = null,
        EventSlug? slug = null)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var authCheck = EnsureModerator(actor);
        if (authCheck.IsFailure)
        {
            return Result<AuditLog>.Failure(authCheck.Error!);
        }

        var updateResult = predictionEvent.UpdateDraft(
            title,
            category,
            description,
            resolutionRules,
            schedule,
            outcomes,
            slug);

        if (updateResult.IsFailure)
        {
            return Result<AuditLog>.Failure(updateResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            slug = predictionEvent.Slug.Value,
            category = predictionEvent.Category.ToString(),
            title = predictionEvent.Title.Value
        });

        return AuditLog.Create(
            actor.Id,
            AuditAction.EventDraftUpdated,
            "event",
            predictionEvent.Id.Value,
            detailsJson,
            utcNow);
    }

    public Result<AuditLog> PublishEvent(
        PredictionEvent predictionEvent,
        User actor,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var authCheck = EnsureModerator(actor);
        if (authCheck.IsFailure)
        {
            return Result<AuditLog>.Failure(authCheck.Error!);
        }

        var publishResult = predictionEvent.Publish(utcNow);
        if (publishResult.IsFailure)
        {
            return Result<AuditLog>.Failure(publishResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            acceptUntilUtc = predictionEvent.Schedule.AcceptUntilUtc,
            eventDateUtc = predictionEvent.Schedule.EventDateUtc
        });

        return AuditLog.Create(
            actor.Id,
            AuditAction.EventPublished,
            "event",
            predictionEvent.Id.Value,
            detailsJson,
            utcNow);
    }

    public Result<AuditLog> PrepareDeleteDraft(
        PredictionEvent predictionEvent,
        User actor,
        bool hasPredictions,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var authCheck = EnsureModerator(actor);
        if (authCheck.IsFailure)
        {
            return Result<AuditLog>.Failure(authCheck.Error!);
        }

        var canDeleteResult = predictionEvent.EnsureCanBeDeleted(hasPredictions);
        if (canDeleteResult.IsFailure)
        {
            return Result<AuditLog>.Failure(canDeleteResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            slug = predictionEvent.Slug.Value,
            title = predictionEvent.Title.Value
        });

        return AuditLog.Create(
            actor.Id,
            AuditAction.EventDraftDeleted,
            "event",
            predictionEvent.Id.Value,
            detailsJson,
            utcNow);
    }

    public Result<AuditLog> RejectUgcProposal(
        PredictionEvent predictionEvent,
        User actor,
        string moderatorComment,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var authCheck = EnsureModerator(actor);
        if (authCheck.IsFailure)
        {
            return Result<AuditLog>.Failure(authCheck.Error!);
        }

        var rejectResult = predictionEvent.Reject(moderatorComment, utcNow);
        if (rejectResult.IsFailure)
        {
            return Result<AuditLog>.Failure(rejectResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            moderatorComment = predictionEvent.ModeratorComment
        });

        return AuditLog.Create(
            actor.Id,
            AuditAction.UgcRejected,
            "event",
            predictionEvent.Id.Value,
            detailsJson,
            utcNow);
    }

    public Result<AuditLog> CancelEvent(
        PredictionEvent predictionEvent,
        User actor,
        string reason,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);

        var authCheck = EnsureModerator(actor);
        if (authCheck.IsFailure)
        {
            return Result<AuditLog>.Failure(authCheck.Error!);
        }

        var cancelResult = predictionEvent.Cancel(reason, utcNow);
        if (cancelResult.IsFailure)
        {
            return Result<AuditLog>.Failure(cancelResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            reason = predictionEvent.ModeratorComment
        });

        return AuditLog.Create(
            actor.Id,
            AuditAction.EventCanceled,
            "event",
            predictionEvent.Id.Value,
            detailsJson,
            utcNow);
    }

    private static Result EnsureModerator(User actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.HasModerationRights())
        {
            return Result.Failure(DomainError.Forbidden(
                "Выполнять модераторские операции с событиями могут только модераторы и администраторы."));
        }

        if (actor.Id.IsEmpty)
        {
            return Result.Failure(DomainError.Validation(
                "actorId",
                "Идентификатор модератора не может быть пустым."));
        }

        return Result.Success();
    }
}
