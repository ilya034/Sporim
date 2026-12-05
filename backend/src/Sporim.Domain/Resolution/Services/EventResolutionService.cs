using System.Text.Json;
using Sporim.Domain.Events;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.ValueObjects;

namespace Sporim.Domain.Resolution.Services;

public sealed class EventResolutionService
{
    public Result<EventResolutionOutcome> ResolveEvent(
        PredictionEvent predictionEvent,
        User actor,
        OutcomeId winningOutcomeId,
        FactSummary factSummary,
        ProofSourceUrl? sourceUrl,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(predictionEvent);
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(factSummary);

        if (!actor.HasModerationRights())
        {
            return Result<EventResolutionOutcome>.Failure(
                DomainError.Forbidden(
                    "Фиксировать официальный исход события могут только модераторы и администраторы."));
        }

        if (actor.Id.IsEmpty)
        {
            return Result<EventResolutionOutcome>.Failure(
                DomainError.Validation("resolvedBy", "Идентификатор модератора не может быть пустым."));
        }

        var markResult = predictionEvent.MarkResolved(winningOutcomeId, utcNow);
        if (markResult.IsFailure)
        {
            return Result<EventResolutionOutcome>.Failure(markResult.Error!);
        }

        var resolutionResult = EventResolution.Create(
            predictionEvent.Id,
            winningOutcomeId,
            factSummary,
            sourceUrl,
            actor.Id,
            utcNow);

        if (resolutionResult.IsFailure)
        {
            return Result<EventResolutionOutcome>.Failure(resolutionResult.Error!);
        }

        var detailsJson = JsonSerializer.Serialize(new
        {
            winningOutcomeId = winningOutcomeId.Value,
            factSummary = factSummary.Value,
            sourceUrl = sourceUrl?.Value.AbsoluteUri
        });

        var auditResult = AuditLog.Create(
            actor.Id,
            AuditAction.EventResolved,
            "event",
            predictionEvent.Id.Value,
            detailsJson,
            utcNow);

        if (auditResult.IsFailure)
        {
            return Result<EventResolutionOutcome>.Failure(auditResult.Error!);
        }

        return Result<EventResolutionOutcome>.Success(new EventResolutionOutcome(
            resolutionResult.Value,
            auditResult.Value));
    }
}
