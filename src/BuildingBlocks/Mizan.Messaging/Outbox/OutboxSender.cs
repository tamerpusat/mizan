using System.Diagnostics;
using System.Text.Json;
using Mizan.Database;
using Mizan.UseCases.Messaging;

namespace Mizan.Messaging.Outbox;

/// <summary>
/// Writes messages down in the transaction in which they are sent. Either both are saved or neither is. That could
/// not be guaranteed if the broker got them directly, because it knows nothing of the transaction.
/// </summary>
internal sealed class OutboxSender(DbSession session, OutboxSignal signal) : IMessageSender
{
    public void Send(object message, MessageContext context)
    {
        session.Enqueue(
            Sql.Outbox.Insert,
            new
            {
                context.Id,
                Name = MessageNameAttribute.Of(message.GetType()),
                Payload = JsonSerializer.Serialize(message, message.GetType(), Envelope.Json),
                context.OccurredAt,
                TraceParent = Activity.Current?.Id,
            });
        session.AfterCommit(signal.Raise);
    }
}
