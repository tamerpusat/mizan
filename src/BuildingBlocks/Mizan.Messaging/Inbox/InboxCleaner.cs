using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Workers;

namespace Mizan.Messaging.Inbox;

/// <summary>Keeps the memory of the inbox from growing forever.</summary>
internal sealed class InboxCleaner(IServiceScopeFactory scopes, TimeProvider clock, ILogger<InboxCleaner> logger)
    : PersistentWorker(logger)
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task WorkAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        do
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<InboxStore>().ForgetAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
