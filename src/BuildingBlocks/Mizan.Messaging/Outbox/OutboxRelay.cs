using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Mizan.Database;
using Mizan.UseCases.Diagnostics;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Mizan.Messaging.Outbox;

/// <summary>
/// Hands messages over to the broker, and deletes them when it has confirmed that it has them. If something breaks
/// in between, they are sent again. So a receiver may get a message twice, but never misses one.
/// </summary>
internal sealed partial class OutboxRelay(
    DbSession session, Broker broker, TimeProvider clock, ILogger<OutboxRelay> logger)
{
    public const int BatchSize = 100;

    /// <summary>How long a message has to wait that no queue wants. Meanwhile it is not in the way of the others.</summary>
    public static readonly TimeSpan BetweenAttempts = TimeSpan.FromMinutes(1);

    /// <returns>False if nothing is left that could be sent now.</returns>
    public async Task<bool> SendBatchAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await using var transaction = session.Begin();

        var now = clock.GetUtcNow();
        var messages = await session.QueryAsync<Message>(
            Sql.Outbox.LockNext, new { ReturnedBefore = now - BetweenAttempts, Limit = BatchSize }, cancellationToken);
        if (messages.Count == 0)
        {
            return false;
        }

        // Together, because the broker needs hardly any longer to write a hundred messages to its disk than one.
        var isSent = await Task.WhenAll(messages.Select(message => SendAsync(message, channel, cancellationToken)));
        var sent = messages.Where((_, index) => isSent[index]).ToArray();
        session.Enqueue(Sql.Outbox.Delete, new { Ids = sent.Select(message => message.Id).ToArray() });

        var returned = messages.Except(sent).ToArray();
        if (returned.Length > 0)
        {
            session.Enqueue(Sql.Outbox.MarkReturned, new { Ids = returned.Select(message => message.Id).ToArray(), Now = now });
            LogNobodyWants(returned.Length, string.Join(", ", returned.Select(message => message.Name).Distinct()));
        }

        await transaction.CommitAsync(cancellationToken);
        return messages.Count == BatchSize;
    }

    /// <returns>False if the broker has given the message back.</returns>
    private async Task<bool> SendAsync(Message message, IChannel channel, CancellationToken cancellationToken)
    {
        // Whoever looks at the trace of a payment also sees what happened afterwards because of it.
        using var span = Telemetry.ContinueTrace(message.TraceParent, $"send {message.Name}", ActivityKind.Producer);
        var forwarded = message with { TraceParent = span?.Id ?? message.TraceParent };

        try
        {
            // This returns when the message is safe. "Mandatory" makes it an error if no queue wants the message.
            await channel.BasicPublishAsync(
                message.Exchange,
                message.Name,
                mandatory: true,
                Envelope.Address(forwarded, broker.Service),
                Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken);
            return true;
        }
        catch (PublishReturnException exception)
        {
            span?.SetStatus(ActivityStatusCode.Error, exception.Message);
            return false;
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "{Count} messages stay in the outbox for another minute, because the broker has no queue for them: {Names}")]
    private partial void LogNobodyWants(int count, string names);
}
