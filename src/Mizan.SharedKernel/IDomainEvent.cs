namespace Mizan.SharedKernel;

/// <summary>
/// Something that happened in the domain. Events are stored as JSON, so implementations hold
/// plain values only.
/// </summary>
public interface IDomainEvent
{
    /// <summary>Identifies the event across redeliveries, so that handlers can be idempotent.</summary>
    Guid EventId { get; }

    DateTimeOffset OccurredAt { get; }
}
