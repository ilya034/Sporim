namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class EventOutcomeEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public short SortOrder { get; set; }

    public EventEntity? Event { get; set; }
}
