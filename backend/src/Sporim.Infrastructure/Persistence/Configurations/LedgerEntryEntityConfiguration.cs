using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class LedgerEntryEntityConfiguration : IEntityTypeConfiguration<LedgerEntryEntity>
{
    public void Configure(EntityTypeBuilder<LedgerEntryEntity> builder)
    {
        builder.ToTable("ledger", table =>
        {
            table.HasCheckConstraint("chk_ledger_amount_delta_non_zero", "amount_delta <> 0");
        });

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(l => l.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(l => l.AmountDelta)
            .HasColumnName("amount_delta")
            .IsRequired();

        builder.Property(l => l.Reason)
            .HasColumnName("reason")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<LedgerReason>.Instance)
            .IsRequired();

        builder.Property(l => l.ReferenceType)
            .HasColumnName("reference_type")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<LedgerReferenceType>.Instance)
            .IsRequired();

        builder.Property(l => l.ReferenceId)
            .HasColumnName("reference_id")
            .IsRequired();

        builder.Property(l => l.Description)
            .HasColumnName("description")
            .HasMaxLength(LedgerEntry.MaxDescriptionLength)
            .IsRequired();

        builder.Property(l => l.CreatedAtUtc)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne(l => l.Wallet)
            .WithMany(w => w.LedgerEntries)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.UserId, l.Reason, l.ReferenceType, l.ReferenceId })
            .HasDatabaseName("ux_ledger_idempotency")
            .IsUnique();

        builder.HasIndex(l => new { l.UserId, l.CreatedAtUtc })
            .HasDatabaseName("ix_ledger_user_created_at")
            .IsDescending(false, true);
    }
}
