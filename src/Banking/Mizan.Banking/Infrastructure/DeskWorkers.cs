using Mizan.Banking.Application;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Application.Statements;
using Mizan.Banking.Application.TopUps;
using Mizan.Workers;

namespace Mizan.Banking.Infrastructure;

/// <summary>
/// Looks every second whether the bank has to be asked something. There are several of these, in every instance: one that
/// waits for an answer should not keep the others from asking.
/// </summary>
internal abstract class DeskWorker<TDesk>(IServiceScopeFactory scopes, ILogger logger) : PersistentWorker(logger)
    where TDesk : IBankDesk
{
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
        return await scope.ServiceProvider.GetRequiredService<TDesk>().ServeNextAsync(cancellationToken);
    }
}

internal sealed class PayoutWorker(IServiceScopeFactory scopes, ILogger<PayoutWorker> logger)
    : DeskWorker<PayoutDesk>(scopes, logger);

internal sealed class TopUpWorker(IServiceScopeFactory scopes, ILogger<TopUpWorker> logger)
    : DeskWorker<TopUpDesk>(scopes, logger);

internal sealed class StatementWorker(IServiceScopeFactory scopes, ILogger<StatementWorker> logger)
    : DeskWorker<StatementDesk>(scopes, logger);
