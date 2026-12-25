using Mizan.Banking.Application.Payouts;
using Mizan.Workers;

namespace Mizan.Banking.Infrastructure;

/// <summary>
/// Looks every second whether the bank has to be asked something. There are several of these, in every instance: one that
/// waits for an answer should not keep the others from asking.
/// </summary>
internal sealed class PayoutWorker(IServiceScopeFactory scopes, ILogger<PayoutWorker> logger) : PersistentWorker(logger)
{
    public const int AtOnce = 4;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    protected override async Task WorkAsync(CancellationToken stoppingToken)
    {
        while (true)
        {
            while (await ServeNextAsync(stoppingToken))
            {
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task<bool> ServeNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PayoutDesk>().ServeNextAsync(cancellationToken);
    }
}
