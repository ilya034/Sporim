using Sporim.Domain.Analytics;
using Sporim.Domain.Events;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Mappers;
using Sporim.Infrastructure.Persistence.Outbox;

namespace Sporim.Infrastructure.Persistence;

internal sealed class AggregateTracker
{
    private readonly Dictionary<object, DomainEventSource> _eventSources = new(ReferenceEqualityComparer.Instance);

    public TrackedAggregateMap<UserId, User, UserEntity> Users { get; } = new();
    public TrackedAggregateMap<UserId, Wallet, WalletEntity> Wallets { get; } = new();
    public TrackedAggregateMap<EventId, PredictionEvent, EventEntity> Events { get; } = new();
    public TrackedAggregateMap<PredictionId, Prediction, PredictionEntity> Predictions { get; } = new();
    public TrackedAggregateMap<UserId, UserStats, UserStatsEntity> UserStats { get; } = new();
    public TrackedAggregateMap<PredictionId, ProofMediaMetadata, ProofMediaMetadataEntity> ProofMedia { get; } = new();

    public User TrackUser(User user, UserEntity entity)
    {
        return Users.Track(user, entity, TrackDomainEvents);
    }

    public Wallet TrackWallet(Wallet wallet, WalletEntity entity)
    {
        return Wallets.Track(wallet, entity, TrackDomainEvents);
    }

    public PredictionEvent TrackEvent(PredictionEvent predictionEvent, EventEntity entity)
    {
        return Events.Track(predictionEvent, entity, TrackDomainEvents);
    }

    public Prediction TrackPrediction(Prediction prediction, PredictionEntity entity)
    {
        return Predictions.Track(prediction, entity, TrackDomainEvents);
    }

    public EventEntity? UntrackEvent(EventId id)
    {
        if (!Events.TryUntrack(id, out var aggregate, out var entity))
        {
            return null;
        }

        UntrackDomainEvents(aggregate);
        return entity;
    }

    public UserStats TrackUserStats(UserStats stats, UserStatsEntity entity)
    {
        return UserStats.Track(stats, entity, TrackDomainEvents);
    }

    public ProofMediaMetadata TrackProofMedia(ProofMediaMetadata metadata, ProofMediaMetadataEntity entity)
    {
        return ProofMedia.Track(metadata, entity, TrackDomainEvents);
    }

    public void TrackDomainEvents<TId>(AggregateRoot<TId> aggregate)
        where TId : notnull
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        if (!_eventSources.ContainsKey(aggregate))
        {
            _eventSources[aggregate] = new DomainEventSource(
                () => aggregate.DomainEvents,
                aggregate.ClearDomainEvents);
        }
    }

    public void UntrackDomainEvents<TId>(AggregateRoot<TId> aggregate)
        where TId : notnull
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        _eventSources.Remove(aggregate);
    }

    public void SyncChangesToDbContext(SporimDbContext dbContext)
    {
        foreach (var (aggregate, entity) in Users.Entries)
        {
            UserMapper.ApplyToEntity(aggregate, entity);
        }

        var localLedgerIds = dbContext.LedgerEntries.Local
            .Select(l => l.Id)
            .ToHashSet();

        foreach (var (wallet, entity) in Wallets.Entries)
        {
            WalletMapper.ApplyToEntity(wallet, entity);

            foreach (var recorded in wallet.RecordedEntries)
            {
                if (localLedgerIds.Add(recorded.Id.Value))
                {
                    dbContext.LedgerEntries.Add(WalletMapper.ToEntity(recorded));
                }
            }
        }

        foreach (var (predictionEvent, entity) in Events.Entries)
        {
            EventMapper.ApplyToEntity(predictionEvent, entity, dbContext);
        }

        foreach (var (prediction, entity) in Predictions.Entries)
        {
            PredictionMapper.ApplyToEntity(prediction, entity);
        }

        foreach (var (stats, entity) in UserStats.Entries)
        {
            UserStatsMapper.ApplyToEntity(stats, entity);
        }

        foreach (var (metadata, entity) in ProofMedia.Entries)
        {
            ProofMediaMetadataMapper.ApplyToEntity(metadata, entity);
        }

        var localOutboxIds = dbContext.OutboxMessages.Local
            .Select(o => o.Id)
            .ToHashSet();

        foreach (var source in _eventSources.Values)
        {
            foreach (var domainEvent in source.GetEvents())
            {
                if (localOutboxIds.Add(domainEvent.DomainEventId))
                {
                    dbContext.OutboxMessages.Add(OutboxSerializer.ToOutboxMessage(domainEvent));
                }
            }
        }
    }

    public void ClearPendingArtifactsAfterSave()
    {
        foreach (var (wallet, _) in Wallets.Entries)
        {
            wallet.ClearRecordedEntries();
        }

        foreach (var source in _eventSources.Values)
        {
            source.ClearEvents();
        }
    }

    public void Clear()
    {
        Users.Clear();
        Wallets.Clear();
        Events.Clear();
        Predictions.Clear();
        UserStats.Clear();
        ProofMedia.Clear();
        _eventSources.Clear();
    }
}
