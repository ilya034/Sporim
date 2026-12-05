using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;

namespace Sporim.Domain.Sharing;

public interface IProofMediaRepository
{
    Task<ProofMediaMetadata?> GetByPredictionIdAsync(PredictionId predictionId, CancellationToken cancellationToken = default);
    Task<ProofMediaMetadata?> GetByShortCodeAsync(ShortCode shortCode, CancellationToken cancellationToken = default);
    Task AddAsync(ProofMediaMetadata metadata, CancellationToken cancellationToken = default);
}
