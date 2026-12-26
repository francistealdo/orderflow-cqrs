namespace OrderFlow.BuildingBlocks.Domain.Entities;

public abstract class Entity<TId> : IEquatable<Entity<TId>> where TId : notnull
{
    protected Entity(TId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (EqualityComparer<TId>.Default.Equals(id, default))
            throw new ArgumentException("An entity requires a non-default identifier.", nameof(id));

        Id = id;
    }

    public TId Id { get; }

    public bool Equals(Entity<TId>? other) =>
        other is not null && GetType() == other.GetType() &&
        EqualityComparer<TId>.Default.Equals(Id, other.Id);

    public sealed override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);

    public sealed override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}
