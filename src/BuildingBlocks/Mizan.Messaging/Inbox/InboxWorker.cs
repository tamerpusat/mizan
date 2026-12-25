using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Workers;

namespace Mizan.Messaging.Inbox;

/// <summary>
/// Handles messages as soon as they are in the inbox. It also looks every second, for those that have to be tried again
/// and for those of an instance that has died. Any number of instances can do this at once.
/// </summary>
internal sealed class InboxWorker(IServiceScopeFactory scopes, InboxSignal signal, ILogger<InboxWorker> logger)
    : PersistentWorker(logger)
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    protected override async Task WorkAsync(CancellationToken stoppingToken)
    {
        while (true)
        {
            while (await ProcessBatchAsync(stoppingToken))
            {
            }

            await signal.WaitAsync(Interval, stoppingToken);
        }
    }

    private async Task<bool> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<InboxProcessor>().ProcessBatchAsync(cancellationToken);
    }
}
