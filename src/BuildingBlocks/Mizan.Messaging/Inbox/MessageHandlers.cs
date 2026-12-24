using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Mizan.UseCases.Messaging;

namespace Mizan.Messaging.Inbox;

/// <summary>Knows who takes care of which message.</summary>
internal sealed class MessageHandlers
{
    private readonly Dictionary<string, IRoute> _routes = [];

    /// <summary>The names of all messages that this service understands.</summary>
    public IReadOnlyCollection<string> Names => _routes.Keys;

    /// <summary>Finds every class in the assembly that handles a message.</summary>
    public static MessageHandlers Register(Assembly assembly, IServiceCollection services)
    {
        var handlers = new MessageHandlers();
        foreach (var (handler, contract) in
            from type in assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IMessageHandler<>)
            select (type, contract))
        {
            var message = contract.GetGenericArguments()[0];
            var route = (IRoute)Activator.CreateInstance(typeof(Route<>).MakeGenericType(message))!;
            handlers._routes.Add(MessageNameAttribute.Of(message), route);
            services.AddScoped(contract, handler);
        }

        return handlers;
    }

    public Task HandleAsync(Message message, IServiceProvider services, CancellationToken cancellationToken) =>
        _routes.TryGetValue(message.Name, out var route)
            ? route.HandleAsync(message, services, cancellationToken)
            : throw new InvalidOperationException($"This version of the service does not know what to do with {message.Name}.");

    private interface IRoute
    {
        Task HandleAsync(Message message, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class Route<T> : IRoute
    {
        public Task HandleAsync(Message message, IServiceProvider services, CancellationToken cancellationToken) =>
            services.GetRequiredService<IMessageHandler<T>>().HandleAsync(
                JsonSerializer.Deserialize<T>(message.Payload, Envelope.Json)!,
                new MessageContext(message.Id, message.OccurredAt),
                cancellationToken);
    }
}
