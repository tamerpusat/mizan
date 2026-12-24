using Mizan.Database;
using Mizan.Ledger.Application.Notifications;
using Mizan.Ledger.Application.Notifications.GetNotifications;

namespace Mizan.Ledger.Persistence.Repositories;

internal sealed class NotificationRepository(DbSession session) : INotificationRepository
{
    public Task NotifyOwnerAsync(
        Guid walletId, Announcement announcement, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Notifications.InsertForOwner,
            new
            {
                WalletId = walletId,
                announcement.EventId,
                Kind = announcement.Kind.ToString(),
                announcement.Amount.Amount,
                Currency = announcement.Amount.Currency.Code,
                announcement.From,
                announcement.OccurredAt,
            });
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<NotificationItem>> GetLatestAsync(
        Guid userId, int limit, CancellationToken cancellationToken) =>
        session.QueryAsync<NotificationItem>(
            Sql.Notifications.GetLatest, new { UserId = userId, Limit = limit }, cancellationToken);
}
