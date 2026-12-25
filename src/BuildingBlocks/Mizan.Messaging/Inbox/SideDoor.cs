using System.Diagnostics;
using Mizan.UseCases.Messaging;

namespace Mizan.Messaging.Inbox;

internal sealed class SideDoor(InboxStore store, InboxSignal signal) : IInbox
{
    public async Task ReceiveAsync(
        string name, string payload, MessageContext context, CancellationToken cancellationToken)
    {
        await store.AddAsync(
            [new Message(context.Id, name, payload, context.OccurredAt.ToUniversalTime(), Activity.Current?.Id)],
            cancellationToken);
        signal.Raise();
    }
}
