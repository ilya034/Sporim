using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events;

public sealed class FavoriteEvent : AggregateRoot<FavoriteEventId>
{
    private FavoriteEvent(
        FavoriteEventId id,
        UserId userId,
        EventId eventId,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        UserId = userId;
        EventId = eventId;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public UserId UserId { get; }
    public EventId EventId { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public static Result<FavoriteEvent> Create(
        UserId userId,
        EventId eventId,
        DateTimeOffset utcNow,
        FavoriteEventId? id = null)
    {
        if (userId.IsEmpty)
        {
            return Result<FavoriteEvent>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        if (eventId.IsEmpty)
        {
            return Result<FavoriteEvent>.Failure(DomainError.Validation("eventId",
                "Идентификатор события не может быть пустым."));
        }

        if (id.HasValue && id.Value.IsEmpty)
        {
            return Result<FavoriteEvent>.Failure(DomainError.Validation("favoriteEventId",
                "Идентификатор избранного события не может быть пустым."));
        }

        return Result<FavoriteEvent>.Success(new FavoriteEvent(
            id ?? FavoriteEventId.New(),
            userId,
            eventId,
            utcNow));
    }
}
