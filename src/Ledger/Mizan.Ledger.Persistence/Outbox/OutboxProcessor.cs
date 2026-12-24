using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using Mizan.Database;
using Mizan.Ledger.Application.Abstractions.Messaging;
using Mizan.Ledger.Application.Abstractions.Persistence;
using Mizan.SharedKernel;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Ledger.Persistence.Outbox;

/// <summary>
/// Takes the oldest messages, runs their handlers and deletes them, all in one transaction. Because the
/// handlers use the same connection, what they write to this database happens exactly once.
/// </summary>
internal sealed partial class OutboxProcessor(
    DbSession session,
    IPublisher publisher,
    OutboxMetrics metrics,
    TimeProvider clock,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    public const int MaxAttempts = 8;

    /// <summary>The more messages share a transaction, the less each of them costs.</summary>
    public const int BatchSize = 100;

    private const string BeforeHandlers = "before_handlers";

    public async Task<bool> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var transaction = session.Begin();

        var messages = await session.QueryAsync<OutboxMessage>(
            Sql.Outbox.LockNext, new { Now = clock.GetUtcNow(), Limit = BatchSize }, cancellationToken);
        if (messages.Count == 0)
        {
            return false;
        }

        var handled = await HandleAsync([.. messages], transaction, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var now = clock.GetUtcNow();
        foreach (var message in handled)
        {
            metrics.RecordHandled(message.Type, now - message.OccurredAt);
        }

        return messages.Count == BatchSize;
    }

    /// <summary>
    /// Handles messages together, because that takes far fewer trips to the database than one after the other.
    /// If something goes wrong, it tries each half, and then the halves of a half, until it knows which
    /// messages are to blame.
    /// </summary>
    /// <returns>The messages that were handled.</returns>
    private async Task<IReadOnlyList<OutboxMessage>> HandleAsync(
        OutboxMessage[] messages, DbTransactionScope transaction, CancellationToken cancellationToken)
    {
        var spans = new Stack<Activity?>();
        await transaction.SetSavepointAsync(BeforeHandlers, cancellationToken);
        try
        {
            foreach (var message in messages)
            {
                spans.Push(ContinueTraceOf(message));
                await publisher.Publish(ToNotification(message), cancellationToken);
            }

            session.Enqueue(Sql.Outbox.Delete, new { Ids = messages.Select(message => message.Id).ToArray() });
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

    /// <summary>Whoever looks at the trace of a payment also sees what happened afterwards because of it.</summary>
    private static Activity? ContinueTraceOf(OutboxMessage message)
    {
        _ = ActivityContext.TryParse(message.TraceParent, traceState: null, isRemote: true, out var origin);
        return Telemetry.Spans.StartActivity($"process {message.Type}", ActivityKind.Consumer, origin);
    }

    private static object ToNotification(OutboxMessage message)
    {
        IDomainEvent domainEvent = DomainEventSerializer.Deserialize(message.Type, message.Payload);
        return Activator.CreateInstance(
            typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType()), domainEvent)!;
    }

    private void RecordFailure(OutboxMessage message, Exception exception, Activity? span)
    {
        var now = clock.GetUtcNow();
        var attempts = message.Attempts + 1;
        var givesUp = attempts >= MaxAttempts;

        session.Enqueue(
            Sql.Outbox.RecordFailure,
            new
            {
                message.Id,
                Attempts = attempts,
                NextAttemptAt = now.AddSeconds(Math.Pow(2, attempts)),
                Error = exception.ToString(),
                GivenUpAt = givesUp ? now : (DateTimeOffset?)null,
            });

        metrics.RecordFailure(message.Type);
        span?.SetStatus(ActivityStatusCode.Error);
        span?.AddException(exception);

        if (givesUp)
        {
            LogGivenUp(exception, message.Id, message.Type, attempts);
        }
        else
        {
            LogWillRetry(exception, message.Id, message.Type, attempts);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {Id} ({Type}) failed on attempt {Attempt} and will be retried")]
    private partial void LogWillRetry(Exception exception, Guid id, string type, int attempt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox message {Id} ({Type}) failed {Attempt} times and will not be retried")]
    private partial void LogGivenUp(Exception exception, Guid id, string type, int attempt);

    private sealed record OutboxMessage(
        Guid Id, string Type, string Payload, DateTimeOffset OccurredAt, int Attempts, string? TraceParent);
}
