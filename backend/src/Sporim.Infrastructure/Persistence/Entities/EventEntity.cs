using Sporim.Domain.Events.Enums;

namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class EventEntity
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public Guid CreatorId { get; set; }
    public EventCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ResolutionRules { get; set; } = string.Empty;
    public EventStatus Status { get; set; }
    public DateTimeOffset EventDateUtc { get; set; }
    public DateTimeOffset AcceptUntilUtc { get; set; }
    public string? ModeratorComment { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public uint Version { get; set; }

    public UserEntity? Creator { get; set; }
    public List<EventOutcomeEntity> Outcomes { get; set; } = [];
    public EventResolutionEntity? Resolution { get; set; }
}
