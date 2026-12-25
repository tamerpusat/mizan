using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Workers;
using RabbitMQ.Client;

namespace Mizan.Messaging.Outbox;

/// <summary>
/// Empties the outbox as soon as something is put into it. It also looks every second, for what an instance that has
/// died could not send any more. Any number of instances can do this at once.
/// </summary>
internal sealed class OutboxWorker(
    IServiceScopeFactory scopes, Broker broker, OutboxSignal signal, ILogger<OutboxWorker> logger)
    : PersistentWorker(logger)
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    public static readonly CreateChannelOptions WithConfirms = new(
        publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);

    protected override async Task WorkAsync(CancellationToken stoppingToken)
    {
        await using var connection = await broker.ConnectAsync("outbox", stoppingToken);
        await using var channel = await connection.CreateChannelAsync(WithConfirms, stoppingToken);

        while (true)
        {
            while (await SendBatchAsync(channel, stoppingToken))
            {
            }

            await signal.WaitAsync(Interval, stoppingToken);
        }
    }

    private async Task<bool> SendBatchAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OutboxRelay>().SendBatchAsync(channel, cancellationToken);
    }
}
