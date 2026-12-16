using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public sealed record LedgerTransactionReadModel(
    LedgerEntryId Id,
    long AmountDelta,
    LedgerReason Reason,
    LedgerReferenceType ReferenceType,
    Guid ReferenceId,
    string Description,
    DateTimeOffset CreatedAtUtc);
