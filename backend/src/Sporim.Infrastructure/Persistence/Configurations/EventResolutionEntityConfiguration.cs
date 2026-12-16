using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Resolution.ValueObjects;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class EventResolutionEntityConfiguration : IEntityTypeConfiguration<EventResolutionEntity>
{
    public void Configure(EntityTypeBuilder<EventResolutionEntity> builder)
    {
        builder.ToTable("resolutions");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(r => r.EventId)
            .HasColumnName("event_id")
            .IsRequired();

        builder.Property(r => r.WinningOutcomeId)
            .HasColumnName("winning_outcome_id")
            .IsRequired();

        builder.Property(r => r.FactSummary)
            .HasColumnName("fact_summary")
            .HasMaxLength(FactSummary.MaxLength)
            .IsRequired();

        builder.Property(r => r.SourceUrl)
            .HasColumnName("source_url")
            .HasMaxLength(2048);

        builder.Property(r => r.ResolvedBy)
            .HasColumnName("resolved_by")
            .IsRequired();

        builder.Property(r => r.ResolvedAtUtc)
            .HasColumnName("resolved_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne(r => r.Event)
            .WithOne(e => e.Resolution)
            .HasForeignKey<EventResolutionEntity>(r => r.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.WinningOutcome)
            .WithMany()
            .HasForeignKey(r => r.WinningOutcomeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Resolver)
            .WithMany()
            .HasForeignKey(r => r.ResolvedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.EventId)
            .HasDatabaseName("ux_resolutions_event_id")
            .IsUnique();
    }
}
