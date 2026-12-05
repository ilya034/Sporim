using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Resolution.Policies;

public interface IPayoutPolicy
{
    IReadOnlyDictionary<PredictionId, Points> CalculatePayouts(
        IReadOnlyCollection<Prediction> predictions,
        OutcomeId winningOutcomeId);
}
