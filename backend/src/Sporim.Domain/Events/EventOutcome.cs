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

    public static EventOutcome Rehydrate(
        OutcomeId id,
        EventId eventId,
        OutcomeCode code,
        string title,
        short sortOrder)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException("Идентификатор исхода не может быть пустым.", nameof(id));
        }

        if (eventId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор события не может быть пустым.", nameof(eventId));
        }

        ArgumentNullException.ThrowIfNull(code);

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Название исхода обязательно.", nameof(title));
        }

        if (sortOrder < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder),
                "Порядок сортировки исхода должен быть не меньше 1.");
        }

        return new EventOutcome(id, eventId, code, title.Trim(), sortOrder);
    }
}
