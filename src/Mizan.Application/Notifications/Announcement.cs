using Mizan.Domain.Ledger;

namespace Mizan.Application.Notifications;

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
/// <param name="Counterparty">The name of the other customer, if one is involved.</param>
public sealed record Announcement(
    Guid EventId, NotificationKind Kind, Money Amount, DateTimeOffset OccurredAt, string? Counterparty = null);
