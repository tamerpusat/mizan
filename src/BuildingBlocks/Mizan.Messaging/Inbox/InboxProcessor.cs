using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Mizan.Database;
using Mizan.Messaging.Monitoring;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Messaging.Inbox;

/// <summary>
/// Takes the oldest messages, runs their handlers and marks them as handled, all in one transaction. The handlers use
/// the same connection, so what they write happens exactly once.
/// </summary>
internal sealed partial class InboxProcessor(
    DbSession session,
    MessageHandlers handlers,
    InboxOptions options,
    IServiceProvider services,
    MessagingMetrics metrics,
    TimeProvider clock,
    ILogger<InboxProcessor> logger)
{
    public const int MaxAttempts = 8;

    private const string BeforeHandlers = "before_handlers";

    /// <returns>False if nothing is left to do.</returns>
    public async Task<bool> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var transaction = session.Begin();

        var messages = await session.QueryAsync<Attempt>(
            Sql.Inbox.LockNext, new { Now = clock.GetUtcNow(), Limit = options.AtOnce }, cancellationToken);
        if (messages.Count == 0)
        {
            return false;
        }

        var handled = await HandleAsync([.. messages], transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var now = clock.GetUtcNow();
        foreach (var message in handled)
        {
            metrics.RecordHandled(message.Name, now - message.OccurredAt);
        }

        return messages.Count == options.AtOnce;
    }

    /// <summary>
    /// Handles messages together, because that takes far fewer trips to the database than one after the other. If
    /// something goes wrong, it tries each half, and then the halves of a half, until it knows which messages are to
    /// blame.
    /// </summary>
    /// <returns>The messages that were handled.</returns>
    private async Task<IReadOnlyList<Attempt>> HandleAsync(
        Attempt[] messages, DbTransactionScope transaction, CancellationToken cancellationToken)
    {
        var spans = new Stack<Activity?>();
        await transaction.SetSavepointAsync(BeforeHandlers, cancellationToken);
        try
        {
            foreach (var message in messages)
            {
                spans.Push(Telemetry.ContinueTrace(message.TraceParent, $"process {message.Name}", ActivityKind.Consumer));
                await handlers.HandleAsync(message.ToMessage(), services, cancellationToken);
            }

            session.Enqueue(
                Sql.Inbox.MarkHandled,
                new { Ids = messages.Select(message => message.Id).ToArray(), Now = clock.GetUtcNow() });
            await transaction.FlushAsync(cancellationToken);
            return messages;
        }
#pragma warning disable CA1031 // Whatever a handler throws, one bad message must not stop the others.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            // Undoes what the handlers wrote but keeps the messages locked, so that no other worker can
            // pick them up before the failure has been recorded.
            await transaction.RollBackToSavepointAsync(BeforeHandlers, cancellationToken);

            if (messages is [var culprit])
            {
                RecordFailure(culprit, exception, spans.Peek());
                return [];
            }
        }
        finally
        {
            while (spans.TryPop(out var span))
            {
                span?.Dispose();
            }
        }

        var half = messages.Length / 2;
        return
        [
            .. await HandleAsync(messages[..half], transaction, cancellationToken),
            .. await HandleAsync(messages[half..], transaction, cancellationToken),
        ];
    }

    private void RecordFailure(Attempt message, Exception exception, Activity? span)
    {
        var now = clock.GetUtcNow();
        var attempts = message.Attempts + 1;
        var givesUp = attempts >= MaxAttempts;

        session.Enqueue(
            Sql.Inbox.RecordFailure,
            new
            {
                message.Id,
                Attempts = attempts,
                NextAttemptAt = now.AddSeconds(Math.Pow(2, attempts)),
                Error = exception.ToString(),
                GivenUpAt = givesUp ? now : (DateTimeOffset?)null,
            });

        metrics.RecordFailure(message.Name);
        span?.SetStatus(ActivityStatusCode.Error);
        span?.AddException(exception);

        if (givesUp)
        {
            LogGivenUp(exception, message.Id, message.Name, attempts);
        }
        else
        {
            LogWillRetry(exception, message.Id, message.Name, attempts);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Message {Id} ({Name}) failed on attempt {Attempt} and will be tried again")]
    private partial void LogWillRetry(Exception exception, Guid id, string name, int attempt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {Id} ({Name}) failed {Attempt} times and waits for a person now")]
    private partial void LogGivenUp(Exception exception, Guid id, string name, int attempt);

    private sealed record Attempt(
        Guid Id, string Name, string Payload, DateTimeOffset OccurredAt, string? TraceParent, int Attempts)
    {
        public Message ToMessage() => new(Id, Name, Payload, OccurredAt, TraceParent);
    }
}
