using Sporim.Domain.Analytics;

namespace Sporim.Application.Features.Proofs.Queries;

public sealed record ProofAuthorReadModel(
    string Username,
    string DisplayName,
    string? AvatarUrl,
    PlayerRank Rank,
    decimal WinRate);
