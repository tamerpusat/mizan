namespace Mizan.Notifications.Domain;

/// <summary>
/// Something a customer should know about. It is kept as data and not as a sentence, because the reader chooses the
/// language, and may change it later.
/// </summary>
/// <param name="Id">Identifies it.</param>
/// <param name="UserId">Who is told.</param>
/// <param name="Kind">What has happened.</param>
/// <param name="Amount">How much money it is about. Null if it is about the wallet itself.</param>
/// <param name="Currency">Says which wallet it is: a customer has only one in each currency.</param>
/// <param name="Counterparty">The name of the other customer, if one is involved.</param>
/// <param name="Reason">Why, in one word such as "AccountClosed", if there is something to explain.</param>
/// <param name="CreatedAt">When it happened, and not when the message about it arrived.</param>
internal sealed record Notification(
    Guid Id,
    Guid UserId,
    NotificationKind Kind,
    decimal? Amount,
    string Currency,
    string? Counterparty,
    string? Reason,
    DateTimeOffset CreatedAt)
{
    public static Notification AboutMoney(
        Guid userId,
        NotificationKind kind,
        decimal amount,
        string currency,
        DateTimeOffset occurredAt,
        string? counterparty = null,
        string? reason = null) =>
        new(Guid.CreateVersion7(occurredAt), userId, kind, amount, currency, counterparty, reason, occurredAt);

    public static Notification AboutWallet(
        Guid userId, NotificationKind kind, string currency, DateTimeOffset occurredAt) =>
        new(
            Guid.CreateVersion7(occurredAt),
            userId,
            kind,
            Amount: null,
            currency,
            Counterparty: null,
            Reason: null,
            occurredAt);
}
