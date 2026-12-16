using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries;

public sealed record OutcomeReadModel(
    OutcomeId Id,
    string Code,
    string Title,
    short SortOrder,
    double? ConsensusPercent,
    decimal Coefficient);
