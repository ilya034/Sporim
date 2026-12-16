namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class FavoriteEventEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid EventId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public UserEntity? User { get; set; }
    public EventEntity? Event { get; set; }
}
