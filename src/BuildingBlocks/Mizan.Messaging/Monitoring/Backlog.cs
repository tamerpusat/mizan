namespace Mizan.Messaging.Monitoring;

/// <param name="ToSend">Messages that the broker has not got yet.</param>
/// <param name="OldestToSend">When that happened what the oldest of them is about.</param>
/// <param name="ToHandle">Messages that have arrived and are not dealt with.</param>
/// <param name="OldestToHandle">The same for the oldest of them that nobody has tried to handle yet.</param>
/// <param name="GivenUp">Messages that failed too often and wait for a person.</param>
internal sealed record Backlog(
    long ToSend, DateTimeOffset? OldestToSend, long ToHandle, DateTimeOffset? OldestToHandle, long GivenUp);
