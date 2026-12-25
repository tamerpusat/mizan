using Mizan.UseCases;

namespace Mizan.Notifications.Application.GetNotifications;

internal sealed record GetNotificationsQuery : IQuery<IReadOnlyList<NotificationItem>>;

/// <param name="Id">Identifies it.</param>
/// <param name="Kind">What has happened, for example "MoneyReceived".</param>
/// <param name="Amount">How much money it is about. Null if it is about the wallet itself.</param>
/// <param name="Currency">The currency of the wallet.</param>
/// <param name="Counterparty">The name of the other customer, if one is involved.</param>
/// <param name="Reason">Why, in one word such as "AccountClosed", if there is something to explain.</param>
/// <param name="CreatedAt">When it happened.</param>
internal sealed record NotificationItem(
    Guid Id,
    string Kind,
    decimal? Amount,
    string Currency,
    string? Counterparty,
    string? Reason,
    DateTimeOffset CreatedAt);
