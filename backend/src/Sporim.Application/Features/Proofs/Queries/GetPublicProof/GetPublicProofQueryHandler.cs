using Sporim.Application.Abstractions.Messaging;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Proofs.Queries.GetPublicProof;

public sealed class GetPublicProofQueryHandler(
    IProofReadRepository proofReadRepository,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetPublicProofQuery, PublicProofReadModel>
{
    public async Task<Result<PublicProofReadModel>> HandleAsync(
        GetPublicProofQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.ShortCode))
        {
            return Result<PublicProofReadModel>.Failure(DomainError.ProofNotFound());
        }

        var proof = await proofReadRepository.GetByShortCodeAsync(
            query.ShortCode.Trim(),
            dateTimeProvider.UtcNow,
            cancellationToken);

        return proof is null
            ? Result<PublicProofReadModel>.Failure(DomainError.ProofNotFound())
            : Result<PublicProofReadModel>.Success(proof);
    }
}
