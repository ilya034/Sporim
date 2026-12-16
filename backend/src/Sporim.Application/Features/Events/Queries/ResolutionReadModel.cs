using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries;

public sealed record ResolutionReadModel(
    OutcomeId WinningOutcomeId,
    string FactSummary,
    string? SourceUrl,
    DateTimeOffset ResolvedAtUtc);
