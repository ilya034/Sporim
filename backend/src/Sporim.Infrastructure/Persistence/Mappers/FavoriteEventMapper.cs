using Sporim.Domain.Events;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class FavoriteEventMapper
{
    public static FavoriteEventEntity ToEntity(FavoriteEvent favoriteEvent)
    {
        return new FavoriteEventEntity
        {
            Id = favoriteEvent.Id.Value,
            UserId = favoriteEvent.UserId.Value,
            EventId = favoriteEvent.EventId.Value,
            CreatedAtUtc = favoriteEvent.CreatedAtUtc
        };
    }

    public static FavoriteEvent ToDomain(FavoriteEventEntity entity)
    {
        return RehydrationGuard.Unwrap(
            FavoriteEvent.Create(
                new UserId(entity.UserId),
                new EventId(entity.EventId),
                entity.CreatedAtUtc,
                new FavoriteEventId(entity.Id)),
            nameof(FavoriteEvent));
    }
}
