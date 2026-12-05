using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.IdentityWallet.DomainEvents;

public sealed record UserRegisteredDomainEvent(
    UserId UserId,
    Username Username,
    AuthProvider? AuthProvider,
    DateTimeOffset OccurredAtUtc) : DomainEventBase(OccurredAtUtc);
