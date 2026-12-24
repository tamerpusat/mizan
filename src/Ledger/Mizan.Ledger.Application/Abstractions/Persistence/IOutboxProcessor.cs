namespace Mizan.Ledger.Application.Abstractions.Persistence;

public interface IOutboxProcessor
{
    /// <summary>Hands the oldest waiting events to their handlers.</summary>
    /// <returns>False if nothing is left to do.</returns>
    Task<bool> ProcessBatchAsync(CancellationToken cancellationToken);
}
