using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mizan.Ledger.Application.Abstractions.Persistence;

namespace Mizan.Ledger.Infrastructure.Outbox;

/// <summary>
/// Empties the outbox as soon as something is put into it. It also looks every second, for events that have to be
/// tried again and for those of an instance that has died. Any number of instances can run at once.
/// </summary>
internal sealed partial class OutboxWorker(
    IServiceScopeFactory scopes, IOutboxSignal signal, ILogger<OutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await ProcessBatchAsync(stoppingToken))
                {
                }

                await signal.WaitAsync(PollingInterval, stoppingToken);
            }
#pragma warning disable CA1031 // A database that is briefly unreachable must not end the worker for good.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(exception);
                await Task.Delay(PollingInterval, stoppingToken);
            }
        }
    }

    private async Task<bool> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IOutboxProcessor>().ProcessBatchAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The outbox could not be processed; trying again shortly")]
    private partial void LogFailed(Exception exception);
}
