using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Events.Queries;

public sealed record UserPredictionSummaryReadModel(
    PredictionId Id,
    string ShortCode,
    string ProofUrl,
    OutcomeId OutcomeId,
    string OutcomeTitle,
    long StakeAmount,
    short? EstimatedProbability,
    string? ThesisText,
    DateTimeOffset CreatedAtUtc,
    bool? IsWin,
    long? PayoutAmount,
    DateTimeOffset? CanceledAtUtc = null,
    CancellationQuoteReadModel? CancellationQuote = null,
    decimal? Coefficient = null);
