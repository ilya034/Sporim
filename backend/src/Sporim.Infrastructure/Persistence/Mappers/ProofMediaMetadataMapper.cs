using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class ProofMediaMetadataMapper
{
    public static ProofMediaMetadataEntity ToEntity(ProofMediaMetadata metadata)
    {
        return new ProofMediaMetadataEntity
        {
            PredictionId = metadata.PredictionId.Value,
            ShortCode = metadata.ShortCode.Value,
            OgImageUrl = metadata.OgImageUrl?.AbsoluteUri,
            RenderVersion = metadata.RenderVersion,
            Status = metadata.Status,
            FailureReason = metadata.FailureReason,
            RenderedAtUtc = metadata.RenderedAtUtc
        };
    }

    public static void ApplyToEntity(ProofMediaMetadata metadata, ProofMediaMetadataEntity entity)
    {
        entity.OgImageUrl = metadata.OgImageUrl?.AbsoluteUri;
        entity.RenderVersion = metadata.RenderVersion;
        entity.Status = metadata.Status;
        entity.FailureReason = metadata.FailureReason;
        entity.RenderedAtUtc = metadata.RenderedAtUtc;
    }

    public static ProofMediaMetadata ToDomain(ProofMediaMetadataEntity entity)
    {
        var shortCode = RehydrationGuard.Unwrap(ShortCode.Create(entity.ShortCode), nameof(entity.ShortCode));
        var ogImageUri = RehydrationGuard.ParseOptionalAbsoluteUri(entity.OgImageUrl, nameof(entity.OgImageUrl));

        return ProofMediaMetadata.Rehydrate(
            new PredictionId(entity.PredictionId),
            shortCode,
            ogImageUri,
            entity.RenderVersion,
            entity.Status,
            entity.FailureReason,
            entity.RenderedAtUtc);
    }
}
