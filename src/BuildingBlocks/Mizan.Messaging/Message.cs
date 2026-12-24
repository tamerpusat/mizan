namespace Mizan.Messaging;

/// <param name="Id">Stays the same, however often the message is delivered.</param>
/// <param name="Name">For example "ledger.events.money-transferred.v1".</param>
/// <param name="Payload">What the message says, as JSON.</param>
/// <param name="OccurredAt">When that happened what it is about.</param>
/// <param name="TraceParent">The trace that it belongs to, written as in the header of W3C Trace Context.</param>
internal sealed record Message(Guid Id, string Name, string Payload, DateTimeOffset OccurredAt, string? TraceParent)
{
    /// <summary>The first two parts of the name, for example "ledger.events".</summary>
    public string Exchange => Name[..Name.IndexOf('.', Name.IndexOf('.', StringComparison.Ordinal) + 1)];
}
