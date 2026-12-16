using Sporim.Domain.IdentityWallet.Enums;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal readonly record struct LedgerOperationRecord(
    LedgerReason Reason,
    LedgerReferenceType ReferenceType,
    Guid ReferenceId,
    long AmountDelta);
