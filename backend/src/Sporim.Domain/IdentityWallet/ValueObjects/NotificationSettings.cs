namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed record NotificationSettings(bool MarketAndResultNotificationsEnabled = false)
{
    public static NotificationSettings Default => new(false);
}
