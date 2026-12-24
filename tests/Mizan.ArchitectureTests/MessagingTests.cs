using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Messaging;
using Mizan.Messaging.Inbox;
using Mizan.UseCases.Messaging;

namespace Mizan.ArchitectureTests;

/// <summary>
/// What is sent stands in the code of one service, what is understood in that of another, and the way between them in the
/// configuration of the broker. A message that gets lost between the three would only be missed by a customer.
/// </summary>
public sealed class MessagingTests
{
    private const string DeadLetters = "dead-letters";

    private static readonly Definitions Broker = JsonSerializer.Deserialize<Definitions>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ops", "definitions.json")), JsonSerializerOptions.Web)!;

    /// <summary>The services by the name of their queue, with what they understand and what they send.</summary>
    private static readonly IReadOnlyList<Service> Services =
    [
        .. from application in Assemblies.Applications
           let understood = application.SelectMany(NamesOfHandledMessages).ToHashSet()
           let sent = application.SelectMany(NamesOfMessages).Except(understood).ToHashSet()
           where understood.Count + sent.Count > 0
           select new Service(Assemblies.NameOf(application).ToLowerInvariant(), understood, sent),
    ];

    [Fact]
    public void Every_service_gets_exactly_the_messages_that_it_understands()
    {
        foreach (var service in Services)
        {
            Broker.Bindings.Where(binding => binding.Destination == service.Name)
                .Select(binding => binding.RoutingKey)
                .ShouldBe(service.Understood, ignoreOrder: true, service.Name);
        }

        Broker.Queues.Select(queue => queue.Name)
            .ShouldBe([DeadLetters, .. Services.Where(service => service.Understood.Count > 0).Select(service => service.Name)], ignoreOrder: true);
    }

    [Fact]
    public void Every_message_that_is_sent_arrives_somewhere()
    {
        Services.SelectMany(service => service.Sent).ShouldNotBeEmpty();
        Services.SelectMany(service => service.Sent)
            .Except(Broker.Bindings.Select(binding => binding.RoutingKey))
            .ShouldBeEmpty();
    }

    /// <summary>The first two parts of the name say where the broker takes it, so a typing mistake there would lead nowhere.</summary>
    [Fact]
    public void Every_message_has_a_name_that_leads_it_to_the_right_exchange()
    {
        Services.SelectMany(service => service.Sent.Concat(service.Understood))
            .Where(name => !Envelope.NamePattern().IsMatch(name))
            .ShouldBeEmpty();

        Broker.Bindings.Where(binding => binding.Source != DeadLetters)
            .Where(binding => !binding.RoutingKey.StartsWith($"{binding.Source}.", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    /// <summary>Otherwise the domain could raise an event that nobody ever hears of.</summary>
    [Fact]
    public void Every_event_of_the_ledger_is_announced()
    {
        var events = typeof(LedgerTransaction).Assembly.GetTypes().Where(type => type.IsAssignableTo(typeof(IDomainEvent)));

        events.Select(type => $"{type.Name}Message").ShouldBe(
            typeof(EventPublisher).Assembly.GetTypes()
                .Where(type => type.GetCustomAttribute<MessageNameAttribute>()?.Name.StartsWith("ledger.events.", StringComparison.Ordinal) == true)
                .Select(type => type.Name),
            ignoreOrder: true);
    }

    private static IEnumerable<string> NamesOfMessages(Assembly assembly) => assembly.GetTypes()
        .Select(type => type.GetCustomAttribute<MessageNameAttribute>()?.Name)
        .OfType<string>();

    private static IEnumerable<string> NamesOfHandledMessages(Assembly assembly) =>
        MessageHandlers.Register(assembly, new ServiceCollection()).Names;

    private sealed record Service(string Name, IReadOnlySet<string> Understood, IReadOnlySet<string> Sent);

    private sealed record Definitions(IReadOnlyList<Queue> Queues, IReadOnlyList<Binding> Bindings);

    private sealed record Queue(string Name);

    private sealed record Binding(
        string Source, string Destination, [property: JsonPropertyName("routing_key")] string RoutingKey);
}
