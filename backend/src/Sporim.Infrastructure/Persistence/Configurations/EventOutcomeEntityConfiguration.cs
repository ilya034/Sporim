using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class EventOutcomeEntityConfiguration : IEntityTypeConfiguration<EventOutcomeEntity>
{
    public void Configure(EntityTypeBuilder<EventOutcomeEntity> builder)
    {
        builder.ToTable("event_outcomes", table =>
        {
            table.HasCheckConstraint("chk_event_outcomes_sort_order_positive", "sort_order >= 1");
        });

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(o => o.EventId)
            .HasColumnName("event_id")
            .IsRequired();

        builder.Property(o => o.Code)
            .HasColumnName("code")
            .HasMaxLength(OutcomeCode.MaxLength)
            .IsRequired();

        builder.Property(o => o.Title)
            .HasColumnName("title")
            .HasMaxLength(OutcomeDraft.MaxTitleLength)
            .IsRequired();

        builder.Property(o => o.SortOrder)
            .HasColumnName("sort_order")
            .IsRequired();

        builder.HasOne(o => o.Event)
            .WithMany(e => e.Outcomes)
            .HasForeignKey(o => o.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => new { o.EventId, o.Code })
            .HasDatabaseName("ux_event_outcomes_event_code")
            .IsUnique();

        builder.HasIndex(o => new { o.EventId, o.SortOrder })
            .HasDatabaseName("ux_event_outcomes_event_sort_order")
            .IsUnique();
    }
}
