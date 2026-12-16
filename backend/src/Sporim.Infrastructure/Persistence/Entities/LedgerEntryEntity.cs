using Sporim.Domain.IdentityWallet.Enums;

namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class LedgerEntryEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public long AmountDelta { get; set; }
    public LedgerReason Reason { get; set; }
    public LedgerReferenceType ReferenceType { get; set; }
    public Guid ReferenceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }

    public WalletEntity? Wallet { get; set; }
}
