using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mizan.Application.Abstractions.Persistence;

namespace Mizan.Infrastructure.Outbox;

/// <summary>Empties the outbox, then looks again every second. Any number of instances can run at once.</summary>
internal sealed partial class OutboxWorker(IServiceScopeFactory scopes, ILogger<OutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollingInterval);
        do
        {
            try
            {
                while (await ProcessNextAsync(stoppingToken))
                {
                }
            }
#pragma warning disable CA1031 // A database that is briefly unreachable must not end the worker for good.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Every message gets its own scope, and with it its own connection and transaction.</summary>
    private async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IOutboxProcessor>().ProcessNextAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The outbox could not be processed; trying again shortly")]
    private partial void LogFailed(Exception exception);
}
