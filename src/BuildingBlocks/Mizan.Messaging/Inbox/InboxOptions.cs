namespace Mizan.Messaging.Inbox;

/// <param name="AtOnce">How many messages share a transaction.</param>
internal sealed record InboxOptions(int AtOnce);
