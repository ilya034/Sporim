using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class WalletEntityConfiguration : IEntityTypeConfiguration<WalletEntity>
{
    public void Configure(EntityTypeBuilder<WalletEntity> builder)
    {
        builder.ToTable("wallets", table =>
        {
            table.HasCheckConstraint("chk_wallets_balance_non_negative", "balance >= 0");
        });

        builder.HasKey(w => w.UserId);

        builder.Property(w => w.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedNever();

        builder.Property(w => w.Balance)
            .HasColumnName("balance")
            .IsRequired();

        builder.Property(w => w.UpdatedAtUtc)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(w => w.Version)
            .IsRowVersion();

        builder.HasOne(w => w.User)
            .WithOne(u => u.Wallet)
            .HasForeignKey<WalletEntity>(w => w.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
