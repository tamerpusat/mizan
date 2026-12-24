using Mizan.Ledger.Domain.Transactions;

namespace Mizan.Ledger.Application.Notifications;

public enum NotificationKind
{
    MoneyAdded,
    MoneyReceived,
    MoneyReturned,
    MoneyTakenBack,
}

/// <summary>
/// Something a customer should know about. It is kept as data and not as a sentence, because the reader
/// chooses the language, and may change it later.
/// </summary>
/// <param name="EventId">The event behind it. Nobody is told about the same event twice.</param>
/// <param name="From">The wallet of the other customer, if one is involved. The reader is told the name.</param>
public sealed record Announcement(
    Guid EventId, NotificationKind Kind, Money Amount, DateTimeOffset OccurredAt, Guid? From = null);
