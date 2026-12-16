using Sporim.Domain.Sharing;

namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class ProofMediaMetadataEntity
{
    public Guid PredictionId { get; set; }
    public string ShortCode { get; set; } = string.Empty;
    public string? OgImageUrl { get; set; }
    public int RenderVersion { get; set; }
    public MediaRenderStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset? RenderedAtUtc { get; set; }

    public PredictionEntity? Prediction { get; set; }
}
