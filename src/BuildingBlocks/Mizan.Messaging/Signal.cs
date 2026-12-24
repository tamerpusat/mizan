namespace Mizan.Messaging;

/// <summary>Remembers that there is something to do, also when nobody is waiting for it at that moment.</summary>
internal abstract class Signal : IDisposable
{
    private readonly SemaphoreSlim _raised = new(0);

    public void Raise()
    {
        if (_raised.CurrentCount == 0)
        {
            _raised.Release();
        }
    }

    /// <returns>Whether there is something to do. If not, the time is over.</returns>
    public Task<bool> WaitAsync(TimeSpan atMost, CancellationToken cancellationToken) =>
        _raised.WaitAsync(atMost, cancellationToken);

    public void Dispose() => _raised.Dispose();
}
