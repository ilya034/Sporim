using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure.Persistence.Converters;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Configurations;

internal sealed class ProofMediaMetadataEntityConfiguration : IEntityTypeConfiguration<ProofMediaMetadataEntity>
{
    public void Configure(EntityTypeBuilder<ProofMediaMetadataEntity> builder)
    {
        builder.ToTable("proof_media_metadata", table =>
        {
            table.HasCheckConstraint("chk_proof_media_render_version_positive", "render_version >= 1");
        });

        builder.HasKey(m => m.PredictionId);

        builder.Property(m => m.PredictionId)
            .HasColumnName("prediction_id")
            .ValueGeneratedNever();

        builder.Property(m => m.ShortCode)
            .HasColumnName("short_code")
            .HasMaxLength(ShortCode.Length)
            .IsRequired();

        builder.Property(m => m.OgImageUrl)
            .HasColumnName("og_image_url")
            .HasMaxLength(2048);

        builder.Property(m => m.RenderVersion)
            .HasColumnName("render_version")
            .IsRequired();

        builder.Property(m => m.Status)
            .HasColumnName("status")
            .HasMaxLength(32)
            .HasConversion(SnakeCaseEnumConverter<MediaRenderStatus>.Instance)
            .IsRequired();

        builder.Property(m => m.FailureReason)
            .HasColumnName("failure_reason")
            .HasMaxLength(1000);

        builder.Property(m => m.RenderedAtUtc)
            .HasColumnName("rendered_at")
            .HasColumnType("timestamptz");

        builder.HasOne(m => m.Prediction)
            .WithOne(p => p.ProofMedia)
            .HasForeignKey<ProofMediaMetadataEntity>(m => m.PredictionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => m.ShortCode)
            .HasDatabaseName("ux_proof_media_short_code")
            .IsUnique();

        builder.HasIndex(m => m.Status)
            .HasDatabaseName("ix_proof_media_status");
    }
}
