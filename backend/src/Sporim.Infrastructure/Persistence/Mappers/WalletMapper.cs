using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class WalletMapper
{
    public static WalletEntity ToEntity(Wallet wallet)
    {
        return new WalletEntity
        {
            UserId = wallet.UserId.Value,
            Balance = wallet.Balance.Value,
            UpdatedAtUtc = wallet.UpdatedAtUtc
        };
    }

    public static void ApplyToEntity(Wallet wallet, WalletEntity entity)
    {
        entity.Balance = wallet.Balance.Value;
        entity.UpdatedAtUtc = wallet.UpdatedAtUtc;
    }

    public static LedgerEntryEntity ToEntity(LedgerEntry entry)
    {
        return new LedgerEntryEntity
        {
            Id = entry.Id.Value,
            UserId = entry.UserId.Value,
            AmountDelta = entry.AmountDelta.Value,
            Reason = entry.Reason,
            ReferenceType = entry.Reference.Type,
            ReferenceId = entry.Reference.ReferenceId,
            Description = entry.Description,
            CreatedAtUtc = entry.CreatedAtUtc
        };
    }

    public static Wallet ToDomain(WalletEntity entity, IEnumerable<LedgerEntryEntity> ledgerEntries)
    {
        return ToDomain(
            entity,
            ledgerEntries.Select(entry => new LedgerOperationRecord(
                entry.Reason,
                entry.ReferenceType,
                entry.ReferenceId,
                entry.AmountDelta)));
    }

    public static Wallet ToDomain(WalletEntity entity, IEnumerable<LedgerOperationRecord> ledgerOperations)
    {
        var operations = ledgerOperations.Select(entry =>
        {
            var reference = RehydrationGuard.Unwrap(
                LedgerReference.Create(entry.ReferenceType, entry.ReferenceId),
                nameof(entry.ReferenceId));
            var delta = RehydrationGuard.Unwrap(
                PointsDelta.Create(entry.AmountDelta),
                nameof(entry.AmountDelta));
            return (entry.Reason, reference, delta);
        });

        return Wallet.Rehydrate(
            new UserId(entity.UserId),
            Points.FromTrusted(entity.Balance),
            entity.UpdatedAtUtc,
            operations);
    }
}
