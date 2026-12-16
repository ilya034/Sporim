using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.DomainEvents;
using Sporim.Domain.Resolution.ValueObjects;

namespace Sporim.Domain.Resolution;

public sealed class EventResolution : AggregateRoot<ResolutionId>
{
    private EventResolution(
        ResolutionId id,
        EventId eventId,
        OutcomeId winningOutcomeId,
        FactSummary factSummary,
        ProofSourceUrl? sourceUrl,
        UserId resolvedBy,
        DateTimeOffset resolvedAtUtc)
        : base(id)
    {
        EventId = eventId;
        WinningOutcomeId = winningOutcomeId;
        FactSummary = factSummary;
        SourceUrl = sourceUrl;
        ResolvedBy = resolvedBy;
        ResolvedAtUtc = resolvedAtUtc.ToUniversalTime();
    }

    public EventId EventId { get; }
    public OutcomeId WinningOutcomeId { get; }
    public FactSummary FactSummary { get; }
    public ProofSourceUrl? SourceUrl { get; }
    public UserId ResolvedBy { get; }
    public DateTimeOffset ResolvedAtUtc { get; }

    public static Result<EventResolution> Create(
        EventId eventId,
        OutcomeId winningOutcomeId,
        FactSummary factSummary,
        ProofSourceUrl? sourceUrl,
        UserId resolvedBy,
        DateTimeOffset utcNow,
        ResolutionId? id = null)
    {
        ArgumentNullException.ThrowIfNull(factSummary);

        if (eventId.IsEmpty)
        {
            return Result<EventResolution>.Failure(DomainError.Validation("eventId",
                "Идентификатор события не может быть пустым."));
        }

        if (winningOutcomeId.IsEmpty)
        {
            return Result<EventResolution>.Failure(DomainError.Validation("winningOutcomeId",
                "Идентификатор победного исхода не может быть пустым."));
        }

        if (resolvedBy.IsEmpty)
        {
            return Result<EventResolution>.Failure(DomainError.Validation("resolvedBy",
                "Идентификатор модератора не может быть пустым."));
        }

        if (id.HasValue && id.Value.IsEmpty)
        {
            return Result<EventResolution>.Failure(DomainError.Validation("resolutionId",
                "Идентификатор резолюции не может быть пустым."));
        }

        var resolutionId = id ?? ResolutionId.New();
        var resolution = new EventResolution(
            resolutionId,
            eventId,
            winningOutcomeId,
            factSummary,
            sourceUrl,
            resolvedBy,
            utcNow);

        resolution.RaiseDomainEvent(new EventResolvedDomainEvent(
            eventId,
            resolutionId,
            winningOutcomeId,
            resolvedBy,
            resolution.ResolvedAtUtc));

        return Result<EventResolution>.Success(resolution);
    }

    public static EventResolution Rehydrate(
        ResolutionId id,
        EventId eventId,
        OutcomeId winningOutcomeId,
        FactSummary factSummary,
        ProofSourceUrl? sourceUrl,
        UserId resolvedBy,
        DateTimeOffset resolvedAtUtc)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException("Идентификатор резолюции не может быть пустым.", nameof(id));
        }

        if (eventId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор события не может быть пустым.", nameof(eventId));
        }

        if (winningOutcomeId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор победного исхода не может быть пустым.",
                nameof(winningOutcomeId));
        }

        ArgumentNullException.ThrowIfNull(factSummary);

        if (resolvedBy.IsEmpty)
        {
            throw new ArgumentException("Идентификатор модератора не может быть пустым.", nameof(resolvedBy));
        }

        return new EventResolution(
            id,
            eventId,
            winningOutcomeId,
            factSummary,
            sourceUrl,
            resolvedBy,
            resolvedAtUtc);
    }
}
