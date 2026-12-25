using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Messaging.Inbox;
using Mizan.Messaging.Monitoring;
using Mizan.Messaging.Outbox;
using Mizan.UseCases.Messaging;

namespace Mizan.Messaging;

public static class DependencyInjection
{
    public static string GetBrokerConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("Broker")
        ?? throw new InvalidOperationException("Set the connection string 'ConnectionStrings:Broker'.");

    /// <param name="services">The services of the application, which already know the database.</param>
    /// <param name="service">The name of this service. Its queue has the same name.</param>
    /// <param name="connectionString">Where the broker is, and who asks.</param>
    public static IServiceCollection AddMessaging(
        this IServiceCollection services, string service, string connectionString)
    {
        services.AddMigrationsFrom(typeof(DependencyInjection).Assembly);
        services.AddSingleton(new Broker(service, connectionString));
        services.AddSingleton<MessagingMetrics>();
        services.AddHostedService<MessagingMonitor>();

        return services;
    }

    /// <summary>For services that have something to say.</summary>
    public static IServiceCollection AddOutbox(this IServiceCollection services)
    {
        services.AddSingleton<OutboxSignal>();
        services.AddScoped<IMessageSender, OutboxSender>();
        services.AddScoped<OutboxRelay>();
        services.AddHostedService<OutboxWorker>();

        return services;
    }

    /// <summary>For services that listen to others.</summary>
    /// <param name="services">The services of the application.</param>
    /// <param name="handlers">Where the implementations of <see cref="IMessageHandler{TMessage}"/> are.</param>
    /// <param name="atOnce">
    /// How many messages share a transaction. The more they are, the less each of them costs, and the longer they keep
    /// others waiting for the rows that they lock.
    /// </param>
    public static IServiceCollection AddInbox(this IServiceCollection services, Assembly handlers, int atOnce = 100)
    {
        services.AddSingleton<InboxSignal>();
        services.AddSingleton(MessageHandlers.Register(handlers, services));
        services.AddSingleton(new InboxOptions(atOnce));
        services.AddScoped<InboxStore>();
        services.AddScoped<IInbox, SideDoor>();
        services.AddScoped<InboxProcessor>();
        services.AddHostedService<InboxReceiver>();
        services.AddHostedService<InboxWorker>();
        services.AddHostedService<InboxCleaner>();

        return services;
    }
}
