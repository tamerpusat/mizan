namespace Mizan.Ledger.Application.Abstractions.Persistence;

public interface IOutboxSignal
{
    /// <summary>Waits until this instance puts something into the outbox, but not longer than the given time.</summary>
    /// <returns>Whether it did.</returns>
    Task<bool> WaitAsync(TimeSpan atMost, CancellationToken cancellationToken);
}
