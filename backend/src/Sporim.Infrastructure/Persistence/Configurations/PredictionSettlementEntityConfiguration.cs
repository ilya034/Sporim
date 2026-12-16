using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class PredictionSettlementEntityConfiguration : IEntityTypeConfiguration<PredictionSettlementEntity>
{
    public void Configure(EntityTypeBuilder<PredictionSettlementEntity> builder)
    {
        builder.ToTable("prediction_settlements", table =>
        {
            table.HasCheckConstraint("chk_prediction_settlements_payout_non_negative", "payout_amount >= 0");
            table.HasCheckConstraint(
                "chk_prediction_settlements_win_pool_return",
                "NOT (is_win AND is_pool_return)");
            table.HasCheckConstraint(
                "chk_prediction_settlements_pool_return_positive",
                "NOT is_pool_return OR payout_amount > 0");
            table.HasCheckConstraint(
                "chk_prediction_settlements_loss_zero_payout",
                "is_win OR is_pool_return OR payout_amount = 0");
        });

        builder.HasKey(s => s.PredictionId);

        builder.Property(s => s.PredictionId)
            .HasColumnName("prediction_id")
            .ValueGeneratedNever();

        builder.Property(s => s.EventId)
            .HasColumnName("event_id")
            .IsRequired();

        builder.Property(s => s.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(s => s.IsWin)
            .HasColumnName("is_win")
            .IsRequired();

        builder.Property(s => s.PayoutAmount)
            .HasColumnName("payout_amount")
            .IsRequired();

        builder.Property(s => s.SettledAtUtc)
            .HasColumnName("settled_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(s => s.IsPoolReturn)
            .HasColumnName("is_pool_return")
            .IsRequired();

        builder.HasOne(s => s.Prediction)
            .WithOne(p => p.Settlement)
            .HasForeignKey<PredictionSettlementEntity>(s => s.PredictionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Event)
            .WithMany()
            .HasForeignKey(s => s.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => s.EventId)
            .HasDatabaseName("ix_prediction_settlements_event_id");

        builder.HasIndex(s => new { s.UserId, s.SettledAtUtc })
            .HasDatabaseName("ix_prediction_settlements_user_settled_at")
            .IsDescending(false, true);
    }
}
