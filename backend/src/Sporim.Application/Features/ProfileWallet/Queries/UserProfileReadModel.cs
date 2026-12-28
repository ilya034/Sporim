using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public sealed record UserProfileReadModel(
    UserId Id,
    string Username,
    string DisplayName,
    string? AvatarUrl,
    UserRole Role,
    long Balance,
    UserStatsReadModel Stats,
    DateTimeOffset CreatedAtUtc,
    string? Email = null,
    bool? NotificationsEnabled = null);
