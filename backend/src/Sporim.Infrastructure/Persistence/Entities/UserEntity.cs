using Sporim.Domain.IdentityWallet.Enums;

namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class UserEntity
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public AuthProvider? AuthProvider { get; set; }
    public string? ExternalAuthId { get; set; }
    public string? AvatarUrl { get; set; }
    public UserRole Role { get; set; }
    public bool MarketAndResultNotificationsEnabled { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }

    public WalletEntity? Wallet { get; set; }
    public UserStatsEntity? Stats { get; set; }
}
