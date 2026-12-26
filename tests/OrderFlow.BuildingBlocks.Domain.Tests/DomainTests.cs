using OrderFlow.BuildingBlocks.Domain.Entities;
using OrderFlow.BuildingBlocks.Domain.Events;
using OrderFlow.BuildingBlocks.Domain.Exceptions;
using Xunit;

namespace OrderFlow.BuildingBlocks.Domain.Tests;

public class DomainTests
{
    private sealed class Item(Guid id) : Entity<Guid>(id);
    private sealed record Changed(Guid EventId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

    private sealed class Sample(Guid id) : AggregateRoot<Guid>(id)
    {
        public void Record(IDomainEvent change) => RaiseDomainEvent(change);

        public void Confirm()
        {
            if (Version != 1)
                throw new DomainException("Already confirmed.");

            IncrementVersion();
            RaiseDomainEvent(new Changed(Guid.NewGuid(), DateTimeOffset.UtcNow));
        }
    }

    [Fact]
    public void Identity_depends_on_type_and_id_only()
    {
        var id = Guid.NewGuid();
        var first = new Sample(id);
        var second = new Sample(id);
        var set = new HashSet<Entity<Guid>> { first };
        first.Confirm();

        Assert.True(first == second);
        Assert.Contains(second, set);
        Assert.False(first.Equals(new Item(id)));
        Assert.True(first != new Sample(Guid.NewGuid()));
    }

    [Fact]
    public void Empty_identifier_is_rejected() =>
        Assert.Throws<ArgumentException>(() => new Item(Guid.Empty));

    [Fact]
    public void Creation_and_confirmation_preserve_event_order_and_versions()
    {
        var sample = new Sample(Guid.NewGuid());
        var created = new Changed(Guid.NewGuid(), DateTimeOffset.UtcNow);
        sample.Record(created);
        Assert.Equal(1L, sample.Version);

        sample.Confirm();
        Assert.Equal(2L, sample.Version);
        Assert.Collection(sample.DomainEvents,
            e => Assert.Same(created, e),
            e => Assert.NotEqual(created.EventId, e.EventId));

        sample.ClearDomainEvents();
        Assert.Empty(sample.DomainEvents);
        Assert.Equal(2L, sample.Version);
    }

    [Fact]
    public void Rejected_change_preserves_version_and_pending_events()
    {
        var sample = new Sample(Guid.NewGuid());
        sample.Confirm();
        var pending = Assert.Single(sample.DomainEvents);

        Assert.Throws<DomainException>(() => sample.Confirm());
        Assert.Equal(2L, sample.Version);
        Assert.Same(pending, Assert.Single(sample.DomainEvents));
    }

    [Fact]
    public void Pending_events_cannot_be_edited_through_the_public_collection()
    {
        var sample = new Sample(Guid.NewGuid());
        sample.Confirm();
        var events = Assert.IsAssignableFrom<ICollection<IDomainEvent>>(sample.DomainEvents);
        Assert.Throws<NotSupportedException>(() => events.Clear());
        Assert.Throws<ArgumentNullException>(() => sample.Record(null!));
        Assert.Single(sample.DomainEvents);
    }
}
