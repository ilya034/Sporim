using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.Events;

public sealed class EventOutcome : Entity<OutcomeId>
{
    internal EventOutcome(
        OutcomeId id,
        EventId eventId,
        OutcomeCode code,
        string title,
        short sortOrder)
        : base(id)
    {
        EventId = eventId;
        Code = code;
        Title = title;
        SortOrder = sortOrder;
    }

    public EventId EventId { get; }
    public OutcomeCode Code { get; }
    public string Title { get; }
    public short SortOrder { get; }
}
