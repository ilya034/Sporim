using Sporim.Domain.IdentityWallet.Enums;

namespace Sporim.Application.Features.Auth;

public sealed record ExternalAuthProfile(
    AuthProvider Provider,
    string ExternalId,
    string? SuggestedUsername,
    string? DisplayName,
    string? Email,
    string? AvatarUrl);
