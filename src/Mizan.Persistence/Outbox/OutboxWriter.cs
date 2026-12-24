using System.Diagnostics;
using Mizan.SharedKernel;

namespace Mizan.Persistence.Outbox;

/// <summary>
/// Stores the events of an aggregate in the transaction that stores the aggregate itself. Either both
/// are saved or neither is, which publishing to a message broker directly could not guarantee.
/// </summary>
internal sealed class OutboxWriter(DbSession session)
{
    public async Task WriteEventsAsync(AggregateRoot aggregate, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in aggregate.DequeueDomainEvents())
        {
            await session.ExecuteAsync(
                Sql.Outbox.Insert,
                new
                {
                    Id = domainEvent.EventId,
                    Type = DomainEventSerializer.NameOf(domainEvent),
                    Payload = DomainEventSerializer.Serialize(domainEvent),
                    domainEvent.OccurredAt,
                    TraceParent = Activity.Current?.Id,
                },
                cancellationToken);
        }
    }
}
