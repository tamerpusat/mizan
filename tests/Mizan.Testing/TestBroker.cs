using System.Text;
using Mizan.Messaging;
using RabbitMQ.Client;

namespace Mizan.Testing;

public sealed record TestBroker(string Host, int Port, string VirtualHost)
{
    internal const string Operator = "operator";

    /// <summary>For one of the users in ops/rabbitmq/definitions.json.</summary>
    public string ConnectionStringFor(string user) => $"amqp://{user}:{user}@{Host}:{Port}/{VirtualHost}";

    /// <summary>Puts a message into the queue of a service, addressed as another service would do it.</summary>
    public Task DeliverAsync(
        string service, string messageName, string body, DateTimeOffset occurredAt, string? traceParent = null)
    {
        var message = new Message(Guid.CreateVersion7(), messageName, body, occurredAt, traceParent);
        return PutAsync(service, Envelope.Address(message, "test"), body);
    }

    /// <summary>Puts something into a queue, whether it makes sense or not.</summary>
    public Task PutAsync(string queue, BasicProperties properties, string body) => InChannelAsync(async channel =>
    {
        await channel.BasicPublishAsync(
            exchange: string.Empty, queue, mandatory: true, properties, Encoding.UTF8.GetBytes(body));
        return true;
    });

    /// <summary>Takes everything out of a queue that is in it.</summary>
    public Task<IReadOnlyList<BasicGetResult>> TakeAllAsync(string queue) => InChannelAsync<IReadOnlyList<BasicGetResult>>(async channel =>
    {
        var messages = new List<BasicGetResult>();
        while (await channel.BasicGetAsync(queue, autoAck: true) is { } message)
        {
            messages.Add(message);
        }

        return messages;
    });

    private async Task<T> InChannelAsync<T>(Func<IChannel, Task<T>> action)
    {
        await using var connection = await new ConnectionFactory { Uri = new Uri(ConnectionStringFor(Operator)) }.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(
            publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
        return await action(channel);
    }
}
