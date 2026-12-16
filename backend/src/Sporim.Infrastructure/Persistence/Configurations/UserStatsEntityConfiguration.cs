using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Analytics;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class UserStatsEntityConfiguration : IEntityTypeConfiguration<UserStatsEntity>
{
    public void Configure(EntityTypeBuilder<UserStatsEntity> builder)
    {
        builder.ToTable("user_stats", table =>
        {
            table.HasCheckConstraint(
                "chk_user_stats_counts_valid",
                "total_predictions >= resolved_predictions AND resolved_predictions >= wins_count AND wins_count >= 0");
            table.HasCheckConstraint(
                "chk_user_stats_streak_valid",
                "current_streak >= 0 AND max_streak >= current_streak");
            table.HasCheckConstraint(
                "chk_user_stats_win_rate_range",
                "win_rate >= 0 AND win_rate <= 100");
            table.HasCheckConstraint(
                "chk_user_stats_brier_score_range",
                "brier_score IS NULL OR (brier_score >= 0 AND brier_score <= 1)");
        });

        builder.HasKey(s => s.UserId);

        builder.Property(s => s.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedNever();

        builder.Property(s => s.TotalPredictions)
            .HasColumnName("total_predictions")
            .IsRequired();

        builder.Property(s => s.ResolvedPredictions)
            .HasColumnName("resolved_predictions")
            .IsRequired();

        builder.Property(s => s.WinsCount)
            .HasColumnName("wins_count")
            .IsRequired();

        builder.Property(s => s.WinRate)
            .HasColumnName("win_rate")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(s => s.BrierScore)
            .HasColumnName("brier_score")
            .HasPrecision(5, 4);

        builder.Property(s => s.CurrentStreak)
            .HasColumnName("current_streak")
            .IsRequired();

        builder.Property(s => s.MaxStreak)
            .HasColumnName("max_streak")
            .IsRequired();

        builder.Property(s => s.Rank)
            .HasColumnName("rank")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<PlayerRank>.Instance)
            .IsRequired();

        builder.Property(s => s.UpdatedAtUtc)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne(s => s.User)
            .WithOne(u => u.Stats)
            .HasForeignKey<UserStatsEntity>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => new { s.Rank, s.WinRate })
            .HasDatabaseName("ix_user_stats_rank_win_rate")
            .IsDescending(false, true);
    }
}
