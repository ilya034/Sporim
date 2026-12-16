using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class EventEntityConfiguration : IEntityTypeConfiguration<EventEntity>
{
    public void Configure(EntityTypeBuilder<EventEntity> builder)
    {
        builder.ToTable("events", table =>
        {
            table.HasCheckConstraint("chk_events_accept_until_lte_event_date", "accept_until <= event_date");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.Slug)
            .HasColumnName("slug")
            .HasMaxLength(EventSlug.MaxLength)
            .IsRequired();

        builder.Property(e => e.CreatorId)
            .HasColumnName("creator_id")
            .IsRequired();

        builder.Property(e => e.Category)
            .HasColumnName("category")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<EventCategory>.Instance)
            .IsRequired();

        builder.Property(e => e.Title)
            .HasColumnName("title")
            .HasMaxLength(EventTitle.MaxLength)
            .IsRequired();

        builder.Property(e => e.Description)
            .HasColumnName("description")
            .HasMaxLength(PredictionEvent.MaxDescriptionLength)
            .IsRequired();

        builder.Property(e => e.ResolutionRules)
            .HasColumnName("resolution_rules")
            .HasMaxLength(PredictionEvent.MaxResolutionRulesLength)
            .IsRequired();

        builder.Property(e => e.Status)
            .HasColumnName("status")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<EventStatus>.Instance)
            .IsRequired();

        builder.Property(e => e.EventDateUtc)
            .HasColumnName("event_date")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(e => e.AcceptUntilUtc)
            .HasColumnName("accept_until")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(e => e.ModeratorComment)
            .HasColumnName("moderator_comment")
            .HasMaxLength(PredictionEvent.MaxModeratorCommentLength);

        builder.Property(e => e.CreatedAtUtc)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(e => e.Version)
            .IsRowVersion();

        builder.HasOne(e => e.Creator)
            .WithMany()
            .HasForeignKey(e => e.CreatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.Slug)
            .HasDatabaseName("ux_events_slug")
            .IsUnique();

        builder.HasIndex(e => new { e.Status, e.AcceptUntilUtc })
            .HasDatabaseName("ix_events_status_accept_until");

        builder.HasIndex(e => new { e.Category, e.Status })
            .HasDatabaseName("ix_events_category_status");

        builder.HasIndex(e => e.CreatorId)
            .HasDatabaseName("ix_events_creator_id");
    }
}
