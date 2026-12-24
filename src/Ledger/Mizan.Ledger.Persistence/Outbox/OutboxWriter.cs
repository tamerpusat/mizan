using System.Diagnostics;
using Mizan.Database;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Persistence.Outbox;

/// <summary>
/// Stores the events of an aggregate in the transaction that stores the aggregate itself. Either both
/// are saved or neither is, which publishing to a message broker directly could not guarantee.
/// </summary>
internal sealed class OutboxWriter(DbSession session, OutboxSignal signal)
{
    public void WriteEvents(AggregateRoot aggregate)
    {
        foreach (var domainEvent in aggregate.DequeueDomainEvents())
        {
            session.Enqueue(
                Sql.Outbox.Insert,
                new
                {
                    Id = domainEvent.EventId,
                    Type = DomainEventSerializer.NameOf(domainEvent),
                    Payload = DomainEventSerializer.Serialize(domainEvent),
                    domainEvent.OccurredAt,
                    TraceParent = Activity.Current?.Id,
                });
        }

        session.AfterCommit(signal.Raise);
    }
}
