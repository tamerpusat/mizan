using Mizan.Database;

namespace Mizan.Messaging.Inbox;

internal sealed class InboxStore(DbSession session, TimeProvider clock)
{
    /// <summary>
    /// For how long a message is remembered after it has been handled. Nobody will deliver it a second time after that.
    /// </summary>
    public static readonly TimeSpan Memory = TimeSpan.FromDays(7);

    /// <summary>Leaves out what is already there.</summary>
    public Task AddAsync(IReadOnlyCollection<Message> messages, CancellationToken cancellationToken) =>
        session.ExecuteAsync(
            Sql.Inbox.Insert,
            new
            {
                Ids = messages.Select(message => message.Id).ToArray(),
                Names = messages.Select(message => message.Name).ToArray(),
                Payloads = messages.Select(message => message.Payload).ToArray(),
                OccurredAt = messages.Select(message => message.OccurredAt).ToArray(),
                TraceParents = messages.Select(message => message.TraceParent).ToArray(),
                Now = clock.GetUtcNow(),
            },
            cancellationToken);

    public Task ForgetAsync(CancellationToken cancellationToken) => session.ExecuteAsync(
        Sql.Inbox.DeleteHandledBefore, new { Time = clock.GetUtcNow() - Memory }, cancellationToken);
}
