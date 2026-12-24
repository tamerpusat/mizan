using System.Text.Json;
using Mizan.Ledger.Domain.Transactions;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Persistence.Outbox;

/// <summary>
/// Stores an event under its class name rather than its full .NET type name, so that moving a class does
/// not make waiting messages unreadable. Renaming one would: let the outbox run empty before doing that.
/// </summary>
internal static class DomainEventSerializer
{
    private static readonly Dictionary<string, Type> TypesByName = typeof(MoneyTransferred).Assembly
        .GetTypes()
        .Where(type => type.IsAssignableTo(typeof(IDomainEvent)) && !type.IsAbstract)
        .ToDictionary(type => type.Name);

    public static string NameOf(IDomainEvent domainEvent) => domainEvent.GetType().Name;

    public static string Serialize(IDomainEvent domainEvent) =>
        JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), JsonSerializerOptions.Web);

    public static IDomainEvent Deserialize(string name, string payload) =>
        (IDomainEvent)JsonSerializer.Deserialize(payload, TypesByName[name], JsonSerializerOptions.Web)!;
}
