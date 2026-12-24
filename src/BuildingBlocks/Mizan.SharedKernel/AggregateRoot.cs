namespace Mizan.SharedKernel;

/// <summary>An object that is loaded and saved as a whole, and that records what happened to it.</summary>
public abstract class AggregateRoot(Guid id)
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; } = id;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>Hands the recorded events over to the caller, so that none is stored twice.</summary>
    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        IDomainEvent[] events = [.. _domainEvents];
        _domainEvents.Clear();
        return events;
    }
}
