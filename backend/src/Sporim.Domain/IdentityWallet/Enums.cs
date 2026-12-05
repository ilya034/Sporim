namespace Sporim.Domain.IdentityWallet;

public enum UserRole
{
    User,
    Moderator,
    Admin
}

public enum AuthProvider
{
    Telegram,
    Vk
}

public enum LedgerReason
{
    WelcomeBonus,
    PredictionStake,
    PredictionPayout,
    Refund
}

public enum LedgerReferenceType
{
    System,
    Prediction,
    Event
}
