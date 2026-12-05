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
}
