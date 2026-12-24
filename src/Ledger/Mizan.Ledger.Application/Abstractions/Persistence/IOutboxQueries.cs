namespace Mizan.Ledger.Application.Abstractions.Persistence;

public interface IOutboxQueries
{
    Task<OutboxBacklog> GetBacklogAsync(CancellationToken cancellationToken);
}

/// <param name="Waiting">Events that still have to be handled.</param>
/// <param name="OldestUntried">When the oldest event happened that nobody has tried to handle yet.</param>
/// <param name="GivenUp">Events that failed too often and wait for a person.</param>
public sealed record OutboxBacklog(long Waiting, DateTimeOffset? OldestUntried, long GivenUp);
