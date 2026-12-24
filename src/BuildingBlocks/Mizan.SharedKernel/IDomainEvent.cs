namespace Mizan.SharedKernel;

/// <summary>Something that happened in the domain.</summary>
public interface IDomainEvent
{
    /// <summary>
    /// Begins with the time (a UUID of version 7). It is also the id of the message that tells others about the event.
    /// </summary>
    Guid EventId { get; }

    DateTimeOffset OccurredAt { get; }
}
