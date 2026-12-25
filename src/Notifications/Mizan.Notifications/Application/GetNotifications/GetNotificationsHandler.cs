using Mizan.Notifications.Domain;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Notifications.Application.GetNotifications;

internal sealed class GetNotificationsHandler(INotificationRepository notifications, ICurrentUser currentUser)
    : IQueryHandler<GetNotificationsQuery, IReadOnlyList<NotificationItem>>
{
    private const int Limit = 20;

    public async Task<Result<IReadOnlyList<NotificationItem>>> Handle(
        GetNotificationsQuery query, CancellationToken cancellationToken)
    {
        var latest = await notifications.GetLatestAsync(currentUser.Id, Limit, cancellationToken);

        return Result.Success<IReadOnlyList<NotificationItem>>(
            [.. latest.Select(notification => new NotificationItem(
                notification.Id,
                notification.Kind.ToString(),
                notification.Amount,
                notification.Currency,
                notification.Counterparty,
                notification.Reason,
                notification.CreatedAt))]);
    }
}
