using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Resolution;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogEntityConfiguration : IEntityTypeConfiguration<AuditLogEntity>
{
    public void Configure(EntityTypeBuilder<AuditLogEntity> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(a => a.ActorId)
            .HasColumnName("actor_id")
            .IsRequired();

        builder.Property(a => a.Action)
            .HasColumnName("action")
            .HasMaxLength(64)
            .HasConversion(SnakeCaseEnumConverter<AuditAction>.Instance)
            .IsRequired();

        builder.Property(a => a.TargetType)
            .HasColumnName("target_type")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.TargetId)
            .HasColumnName("target_id")
            .IsRequired();

        builder.Property(a => a.DetailsJson)
            .HasColumnName("details_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(a => a.CreatedAtUtc)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne(a => a.Actor)
            .WithMany()
            .HasForeignKey(a => a.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.TargetType, a.TargetId })
            .HasDatabaseName("ix_audit_logs_target");

        builder.HasIndex(a => a.CreatedAtUtc)
            .HasDatabaseName("ix_audit_logs_created_at")
            .IsDescending();
    }
}
