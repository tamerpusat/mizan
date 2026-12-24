using Mizan.Database;
using Mizan.UseCases.Messaging;

namespace Mizan.BuildingBlocks.Tests;

/// <summary>Has the name of a real message, because the broker only knows those. What is in it does not matter to it.</summary>
[MessageName(Name)]
internal sealed record Note(string Text)
{
    public const string Name = "ledger.events.money-deposited.v1";
}

internal sealed class NoteHandler(DbSession session, Func<string, Task> whenHandling) : IMessageHandler<Note>
{
    public async Task HandleAsync(Note message, MessageContext context, CancellationToken cancellationToken)
    {
        session.Enqueue("INSERT INTO notes (text) VALUES (@Text)", new { message.Text });
        await whenHandling(message.Text);
    }
}
