using MediatR;
using Microsoft.Extensions.Logging;
using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Persistence;
using Mizan.SharedKernel;

namespace Mizan.Persistence.Outbox;

/// <summary>
/// Takes one message, runs its handlers and deletes it, all in one transaction. Because the handlers use
/// the same connection, what they write to this database happens exactly once.
/// </summary>
internal sealed partial class OutboxProcessor(
    DbSession session, IPublisher publisher, TimeProvider clock, ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    public const int MaxAttempts = 8;

    private const string BeforeHandlers = "before_handlers";

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await session.BeginAsync(cancellationToken);

        var message = await session.QuerySingleOrDefaultAsync<OutboxMessage>(
            Sql.Outbox.LockNext, new { Now = clock.GetUtcNow() }, cancellationToken);
        if (message is null)
        {
            return false;
        }

        await transaction.SetSavepointAsync(BeforeHandlers, cancellationToken);
        try
        {
            await publisher.Publish(ToNotification(message), cancellationToken);
            await session.ExecuteAsync(Sql.Outbox.Delete, new { message.Id }, cancellationToken);
        }
#pragma warning disable CA1031 // Whatever a handler throws, one bad message must not stop the others.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            // Undoes what the handlers wrote but keeps the message locked, so that no other worker can
            // pick it up before the failure has been recorded.
            await transaction.RollBackToSavepointAsync(BeforeHandlers, cancellationToken);
            await RecordFailureAsync(message, exception, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static object ToNotification(OutboxMessage message)
    {
        IDomainEvent domainEvent = DomainEventSerializer.Deserialize(message.Type, message.Payload);
        return Activator.CreateInstance(
            typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType()), domainEvent)!;
    }

    private async Task RecordFailureAsync(
        OutboxMessage message, Exception exception, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var attempts = message.Attempts + 1;
        var givesUp = attempts >= MaxAttempts;

        await session.ExecuteAsync(
            Sql.Outbox.RecordFailure,
            new
            {
                message.Id,
                Attempts = attempts,
                NextAttemptAt = now.AddSeconds(Math.Pow(2, attempts)),
                Error = exception.ToString(),
                GivenUpAt = givesUp ? now : (DateTimeOffset?)null,
            },
            cancellationToken);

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

    private sealed record OutboxMessage(Guid Id, string Type, string Payload, int Attempts);
}
