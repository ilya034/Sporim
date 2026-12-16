using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class PredictionEntityConfiguration : IEntityTypeConfiguration<PredictionEntity>
{
    public void Configure(EntityTypeBuilder<PredictionEntity> builder)
    {
        builder.ToTable("predictions", table =>
        {
            table.HasCheckConstraint("chk_predictions_stake_non_negative", "stake_amount >= 0");
            table.HasCheckConstraint("chk_predictions_coefficient_positive", "coefficient > 0");
            table.HasCheckConstraint(
                "chk_predictions_estimated_probability_range",
                "estimated_probability IS NULL OR (estimated_probability >= 1 AND estimated_probability <= 99)");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(p => p.ShortCode)
            .HasColumnName("short_code")
            .HasMaxLength(ShortCode.Length)
            .IsRequired();

        builder.Property(p => p.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(p => p.EventId)
            .HasColumnName("event_id")
            .IsRequired();

        builder.Property(p => p.OutcomeId)
            .HasColumnName("outcome_id")
            .IsRequired();

        builder.Property(p => p.StakeAmount)
            .HasColumnName("stake_amount")
            .IsRequired();

        builder.Property(p => p.Coefficient)
            .HasColumnName("coefficient")
            .HasPrecision(10, 2)
            .HasDefaultValue(1.8m)
            .IsRequired();

        builder.Property(p => p.EstimatedProbability)
            .HasColumnName("estimated_probability");

        builder.Property(p => p.ThesisText)
            .HasColumnName("thesis_text")
            .HasMaxLength(ThesisText.MaxLength);

        builder.Property(p => p.IdempotencyKey)
            .HasColumnName("idempotency_key")
            .IsRequired();

        builder.Property(p => p.CreatedAtUtc)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("clock_timestamp()")
            .IsRequired();

        builder.Property(p => p.CanceledAtUtc)
            .HasColumnName("canceled_at")
            .HasColumnType("timestamptz");

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Event)
            .WithMany()
            .HasForeignKey(p => p.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Outcome)
            .WithMany()
            .HasForeignKey(p => p.OutcomeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.ShortCode)
            .HasDatabaseName("ux_predictions_short_code")
            .IsUnique();

        builder.HasIndex(p => p.IdempotencyKey)
            .HasDatabaseName("ux_predictions_idempotency_key")
            .IsUnique();

        builder.HasIndex(p => new { p.UserId, p.EventId })
            .HasDatabaseName("ix_predictions_user_event");

        builder.HasIndex(p => new { p.EventId, p.OutcomeId })
            .HasDatabaseName("ix_predictions_event_outcome");

        builder.HasIndex(p => new { p.UserId, p.CreatedAtUtc })
            .HasDatabaseName("ix_predictions_user_created_at")
            .IsDescending(false, true);
    }
}
