using Mizan.Ledger.Application.Notifications.GetNotifications;

namespace Mizan.Ledger.Application.Notifications;

public interface INotificationRepository
{
    /// <summary>
    /// Tells the owner of a wallet. Does nothing if this event has already been announced to them, or if
    /// the account belongs to nobody.
    /// </summary>
    Task NotifyOwnerAsync(Guid walletId, Announcement announcement, CancellationToken cancellationToken);

    Task<IReadOnlyList<NotificationItem>> GetLatestAsync(Guid userId, int limit, CancellationToken cancellationToken);
}
