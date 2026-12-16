using Sporim.Application.Features.Events.Queries;

namespace Sporim.Application.Features.Proofs.Queries;

public sealed record PublicProofReadModel(
    string ShortCode,
    ProofAuthorReadModel Author,
    ProofEventReadModel Event,
    string OutcomeTitle,
    long StakeAmount,
    short? EstimatedProbability,
    string? ThesisText,
    DateTimeOffset CreatedAtUtc,
    string? OgImageUrl,
    ResolutionReadModel? Resolution,
    bool? IsWin,
    DateTimeOffset? CanceledAtUtc = null);
