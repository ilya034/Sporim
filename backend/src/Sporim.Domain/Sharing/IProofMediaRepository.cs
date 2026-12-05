using Sporim.Domain.Primitives.Ids;
using ShortCode = Sporim.Domain.Predictions.ValueObjects.ShortCode;

namespace Sporim.Domain.Sharing;

public interface IProofMediaRepository
{
    Task<ProofMediaMetadata?> GetByPredictionIdAsync(PredictionId predictionId,
        CancellationToken cancellationToken = default);

    Task<ProofMediaMetadata?> GetByShortCodeAsync(ShortCode shortCode, CancellationToken cancellationToken = default);
    Task AddAsync(ProofMediaMetadata metadata, CancellationToken cancellationToken = default);
}
