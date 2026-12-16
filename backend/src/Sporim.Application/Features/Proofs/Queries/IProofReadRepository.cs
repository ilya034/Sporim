namespace Sporim.Application.Features.Proofs.Queries;

public interface IProofReadRepository
{
    Task<PublicProofReadModel?> GetByShortCodeAsync(
        string shortCode,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
}
