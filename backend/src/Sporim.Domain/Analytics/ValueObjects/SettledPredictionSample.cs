using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Analytics.ValueObjects;

public sealed record SettledPredictionSample(
    PredictionId PredictionId,
    bool IsWin,
    EstimatedProbability? EstimatedProbability,
    DateTimeOffset SettledAtUtc);
