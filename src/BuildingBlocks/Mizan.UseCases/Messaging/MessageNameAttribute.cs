using System.Reflection;

namespace Mizan.UseCases.Messaging;

/// <summary>
/// The name under which a message travels from one service to another: whose it is, what it is, and its version.
/// "ledger.events.money-transferred.v1" is something that has happened in the ledger. The names of what others ask
/// the ledger to do begin with "ledger.commands".
/// </summary>
/// <remarks>
/// Sender and receiver agree on the name and on the JSON, and not on a class. Each of them has its own, with what it
/// needs. A class that they share would force them to be deployed together.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class MessageNameAttribute(string name) : Attribute
{
    public string Name { get; } = name;

    public static string Of(Type message) => message.GetCustomAttribute<MessageNameAttribute>()?.Name
        ?? throw new InvalidOperationException($"{message.Name} needs a name that other services know it by.");
}
