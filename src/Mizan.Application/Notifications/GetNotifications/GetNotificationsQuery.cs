using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Notifications.GetNotifications;

public sealed record GetNotificationsQuery : IQuery<IReadOnlyList<NotificationItem>>;

/// <param name="Kind">The name of a <see cref="NotificationKind"/>.</param>
/// <param name="Counterparty">The name of the other customer, if one is involved.</param>
public sealed record NotificationItem(
    Guid Id, string Kind, decimal Amount, string Currency, string? Counterparty, DateTimeOffset CreatedAt);
