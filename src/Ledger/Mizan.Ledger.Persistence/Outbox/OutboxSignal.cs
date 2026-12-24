using Mizan.Ledger.Application.Abstractions.Persistence;

namespace Mizan.Ledger.Persistence.Outbox;

/// <summary>Remembers that there is something to do, also when nobody is waiting for it at that moment.</summary>
internal sealed class OutboxSignal : IOutboxSignal, IDisposable
{
    private readonly SemaphoreSlim _raised = new(0);

    public void Raise()
    {
        if (_raised.CurrentCount == 0)
        {
            _raised.Release();
        }
    }

    public Task<bool> WaitAsync(TimeSpan atMost, CancellationToken cancellationToken) =>
        _raised.WaitAsync(atMost, cancellationToken);

    public void Dispose() => _raised.Dispose();
}
