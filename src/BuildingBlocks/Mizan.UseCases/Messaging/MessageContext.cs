namespace Mizan.UseCases.Messaging;

/// <param name="Id">Stays the same, however often the message is delivered.</param>
/// <param name="OccurredAt">
/// When that happened what the message is about. Messages can overtake each other, so this says more than the order
/// in which they arrive.
/// </param>
public sealed record MessageContext(Guid Id, DateTimeOffset OccurredAt);
