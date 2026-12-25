using Mizan.Database;
using Mizan.Notifications.Domain;

namespace Mizan.Notifications.Persistence;

internal sealed class NotificationRepository(DbSession session) : INotificationRepository
{
    public Task AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Notifications.Insert,
            new
            {
                notification.Id,
                notification.UserId,
                Kind = notification.Kind.ToString(),
                notification.Amount,
                notification.Currency,
                notification.Counterparty,
                notification.Reason,
                notification.CreatedAt,
            });
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Notification>> GetLatestAsync(
        Guid userId, int limit, CancellationToken cancellationToken) =>
        session.QueryAsync<Notification>(
            Sql.Notifications.GetLatest, new { UserId = userId, Limit = limit }, cancellationToken);
}
