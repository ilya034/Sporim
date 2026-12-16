using Sporim.Domain.Primitives;

namespace Sporim.Infrastructure.Persistence;

internal sealed class DomainEventSource(
    Func<IReadOnlyCollection<IDomainEvent>> getEvents,
    Action clearEvents)
{
    public IReadOnlyCollection<IDomainEvent> GetEvents() => getEvents();

    public void ClearEvents() => clearEvents();
}
