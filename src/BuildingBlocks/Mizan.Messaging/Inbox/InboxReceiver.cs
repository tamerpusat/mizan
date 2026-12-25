using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Workers;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Mizan.Messaging.Inbox;

/// <summary>
/// Puts what the broker delivers into the inbox, and only then says that it has arrived. What is in the inbox can
/// be tried again as often and as late as necessary, without anybody else having to wait for it.
/// </summary>
internal sealed partial class InboxReceiver(
    IServiceScopeFactory scopes, Broker broker, InboxSignal signal, ILogger<InboxReceiver> logger)
    : PersistentWorker(logger)
{
    /// <summary>How many messages the broker delivers before it waits to hear that they have arrived.</summary>
    private const ushort MostUnconfirmed = 200;

    /// <summary>
    /// How long the first message waits for others. The more of them share a transaction, the less each of them costs,
    /// for the service that stores them as well as for its database.
    /// </summary>
    private static readonly TimeSpan PauseForOthers = TimeSpan.FromMilliseconds(20);

    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(1);

    protected override async Task WorkAsync(CancellationToken stoppingToken)
    {
        await using var connection = await broker.ConnectAsync("inbox", stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, MostUnconfirmed, global: false, stoppingToken);

        var deliveries = Channel.CreateUnbounded<Delivery>();
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) =>
        {
            deliveries.Writer.TryWrite(new Delivery(
                delivery.DeliveryTag, Envelope.Open(delivery.BasicProperties, delivery.Body.Span)));
            return Task.CompletedTask;
        };
        consumer.UnregisteredAsync += (_, _) => EndAsync("The queue is gone.");
        consumer.ShutdownAsync += (_, reason) => EndAsync(reason.ReplyText);
        await channel.BasicConsumeAsync(broker.Service, autoAck: false, consumer, stoppingToken);

        try
        {
            while (await deliveries.Reader.WaitToReadAsync(stoppingToken))
            {
                await Task.Delay(PauseForOthers, stoppingToken);

                var batch = new List<Delivery>();
                while (deliveries.Reader.TryRead(out var delivery))
                {
                    batch.Add(delivery);
                }

                await ReceiveAsync(batch, channel, stoppingToken);
            }
        }
        finally
        {
            await HandBackAsync(consumer, channel);
        }

        Task EndAsync(string reason)
        {
            deliveries.Writer.TryComplete(new InvalidOperationException($"The broker has stopped delivering: {reason}"));
            return Task.CompletedTask;
        }
    }

    private async Task ReceiveAsync(List<Delivery> batch, IChannel channel, CancellationToken cancellationToken)
    {
        // Nobody could ever read them. The broker puts them where a person can look at them.
        foreach (var unreadable in batch.Where(delivery => delivery.Message is null))
        {
            LogUnreadable();
            await channel.BasicRejectAsync(unreadable.Tag, requeue: false, cancellationToken);
        }

        var readable = batch.Where(delivery => delivery.Message is not null).ToArray();
        if (readable.Length > 0)
        {
            await StoreAsync([.. readable.Select(delivery => delivery.Message!)], cancellationToken);
            signal.Raise();
            await channel.BasicAckAsync(readable[^1].Tag, multiple: true, cancellationToken);
        }
    }

    /// <summary>
    /// Keeps trying while the database is away. To begin anew would mean to get the same messages again, and the broker
    /// counts how often it has to deliver one: after twenty times it puts the message aside.
    /// </summary>
    private async Task StoreAsync(Message[] messages, CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<InboxStore>().AddAsync(messages, cancellationToken);
                return;
            }
#pragma warning disable CA1031 // Whatever is wrong with the database, the messages must not get lost because of it.
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogCannotStore(exception, messages.Length);
                await Task.Delay(PauseAfterFailure, cancellationToken);
            }
        }
    }

    /// <summary>Politely gives back what has not been stored. Just to hang up would count as a failed delivery.</summary>
    private static async Task HandBackAsync(AsyncEventingBasicConsumer consumer, IChannel channel)
    {
        if (channel.IsOpen)
        {
            foreach (var tag in consumer.ConsumerTags)
            {
                await channel.BasicCancelAsync(tag);
            }

            await channel.BasicNackAsync(deliveryTag: 0, multiple: true, requeue: true);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Something arrived that is no message. It can be looked at in the queue \"dead-letters\" of the broker")]
    private partial void LogUnreadable();

    [LoggerMessage(Level = LogLevel.Error, Message = "{Count} messages could not be put into the inbox; trying again in a moment")]
    private partial void LogCannotStore(Exception exception, int count);

    /// <param name="Tag">The number under which the broker wants to hear what has become of it.</param>
    /// <param name="Message">Null if it cannot be read.</param>
    private sealed record Delivery(ulong Tag, Message? Message);
}
