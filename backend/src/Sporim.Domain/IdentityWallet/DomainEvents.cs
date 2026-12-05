using Sporim.Domain.Primitives;

namespace Sporim.Domain.IdentityWallet;

public sealed record UserRegisteredDomainEvent(
    UserId UserId,
    Username Username,
    AuthProvider? AuthProvider,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);

public sealed record UserProfileUpdatedDomainEvent(
    UserId UserId,
    DisplayName DisplayName,
    EmailAddress? Email,
    bool MarketAndResultNotificationsEnabled,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
