using Microsoft.EntityFrameworkCore;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;
using ShortCode = Sporim.Domain.Predictions.ValueObjects.ShortCode;

namespace Sporim.Infrastructure.Persistence.Repositories;

internal sealed class ProofMediaRepository(SporimDbContext dbContext) : IProofMediaRepository
{
    public async Task<ProofMediaMetadata?> GetByPredictionIdAsync(
        PredictionId predictionId,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Tracker.ProofMedia.TryGet(predictionId, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.ProofMediaMetadata
            .FirstOrDefaultAsync(m => m.PredictionId == predictionId.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task<ProofMediaMetadata?> GetByShortCodeAsync(
        ShortCode shortCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(shortCode);

        if (dbContext.Tracker.ProofMedia.TryFind(m => m.ShortCode == shortCode, out var cached))
        {
            return cached;
        }

        var entity = await dbContext.ProofMediaMetadata
            .FirstOrDefaultAsync(m => m.ShortCode == shortCode.Value, cancellationToken);

        return MapAndTrack(entity);
    }

    public async Task AddAsync(ProofMediaMetadata metadata, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var entity = ProofMediaMetadataMapper.ToEntity(metadata);
        await dbContext.ProofMediaMetadata.AddAsync(entity, cancellationToken);
        dbContext.Tracker.TrackProofMedia(metadata, entity);
    }

    private ProofMediaMetadata? MapAndTrack(ProofMediaMetadataEntity? entity)
    {
        if (entity is null)
        {
            return null;
        }

        var predictionId = new PredictionId(entity.PredictionId);
        if (dbContext.Tracker.ProofMedia.TryGet(predictionId, out var cached))
        {
            return cached;
        }

        var metadata = ProofMediaMetadataMapper.ToDomain(entity);
        return dbContext.Tracker.TrackProofMedia(metadata, entity);
    }
}
