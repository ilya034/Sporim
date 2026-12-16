using Sporim.Domain.Primitives;

namespace Sporim.Infrastructure.Persistence;

internal sealed class TrackedAggregateMap<TId, TAggregate, TEntity>
    where TId : notnull
    where TAggregate : AggregateRoot<TId>
    where TEntity : class
{
    private readonly Dictionary<TId, (TAggregate Aggregate, TEntity Entity)> _entries = [];

    public IEnumerable<(TAggregate Aggregate, TEntity Entity)> Entries => _entries.Values;

    public bool TryGet(TId id, out TAggregate aggregate)
    {
        if (_entries.TryGetValue(id, out var tracked))
        {
            aggregate = tracked.Aggregate;
            return true;
        }

        aggregate = null!;
        return false;
    }

    public bool TryFind(Func<TAggregate, bool> predicate, out TAggregate aggregate)
    {
        foreach (var (candidate, _) in _entries.Values)
        {
            if (predicate(candidate))
            {
                aggregate = candidate;
                return true;
            }
        }

        aggregate = null!;
        return false;
    }

    public TAggregate Track(TAggregate aggregate, TEntity entity, Action<TAggregate> onTracked)
    {
        if (_entries.TryGetValue(aggregate.Id, out var existing))
        {
            return existing.Aggregate;
        }

        _entries[aggregate.Id] = (aggregate, entity);
        onTracked(aggregate);
        return aggregate;
    }

    public bool TryUntrack(TId id, out TAggregate aggregate, out TEntity entity)
    {
        if (_entries.Remove(id, out var tracked))
        {
            aggregate = tracked.Aggregate;
            entity = tracked.Entity;
            return true;
        }

        aggregate = null!;
        entity = null!;
        return false;
    }

    public void Clear()
    {
        _entries.Clear();
    }
}
