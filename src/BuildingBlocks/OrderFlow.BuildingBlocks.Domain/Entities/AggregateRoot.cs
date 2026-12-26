using OrderFlow.BuildingBlocks.Domain.Events;

namespace OrderFlow.BuildingBlocks.Domain.Entities;

public abstract class AggregateRoot<TId> : Entity<TId> where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id) : base(id)
    {
        DomainEvents = _domainEvents.AsReadOnly();
    }

    public long Version { get; private set; } = 1;

    public IReadOnlyList<IDomainEvent> DomainEvents { get; }

    // Creation uses version 1. Advance once per subsequent state change, regardless of event count.
    protected void IncrementVersion() => Version = checked(Version + 1);

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    /// <summary>Clear pending events only after the write transaction commits.</summary>
    public void ClearDomainEvents() => _domainEvents.Clear();
}
