using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.IdentityWallet.DomainEvents;

public sealed record UserProfileUpdatedDomainEvent(
    UserId UserId,
    DisplayName DisplayName,
    EmailAddress? Email,
    bool MarketAndResultNotificationsEnabled,
    DateTimeOffset OccurredAtUtc,
    string? AvatarUrl = null) : DomainEventBase(OccurredAtUtc);
