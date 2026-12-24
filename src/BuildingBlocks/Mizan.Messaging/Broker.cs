using RabbitMQ.Client;

namespace Mizan.Messaging;

/// <summary>The way to RabbitMQ.</summary>
/// <param name="service">The name of this service. Its queue has the same name.</param>
/// <param name="connectionString">Where the broker is, and who asks: "amqp://user:password@host".</param>
internal sealed class Broker(string service, string connectionString)
{
    public string Service { get; } = service;

    /// <param name="purpose">Is shown in the list of connections, next to the name of the service.</param>
    /// <param name="cancellationToken">Gives up.</param>
    public Task<IConnection> ConnectAsync(string purpose, CancellationToken cancellationToken) =>
        new ConnectionFactory
        {
            Uri = new Uri(connectionString),
            ClientProvidedName = $"{Service}: {purpose}",

            // A worker whose connection breaks begins anew. Nobody else is to repair it in the meantime.
            AutomaticRecoveryEnabled = false,
        }.CreateConnectionAsync(cancellationToken);
}
