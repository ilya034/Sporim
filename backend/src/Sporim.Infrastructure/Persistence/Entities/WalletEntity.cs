namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class WalletEntity
{
    public Guid UserId { get; set; }
    public long Balance { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public uint Version { get; set; }

    public UserEntity? User { get; set; }
    public List<LedgerEntryEntity> LedgerEntries { get; set; } = [];
}
