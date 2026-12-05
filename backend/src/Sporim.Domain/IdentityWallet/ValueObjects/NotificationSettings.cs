namespace Sporim.Domain.IdentityWallet.ValueObjects;

public sealed record NotificationSettings(bool MarketAndResultNotificationsEnabled = true)
{
    public static NotificationSettings Default => new(true);
}
