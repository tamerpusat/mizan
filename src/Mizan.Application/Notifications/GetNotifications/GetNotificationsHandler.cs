using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.SharedKernel;

namespace Mizan.Application.Notifications.GetNotifications;

internal sealed class GetNotificationsHandler(INotificationRepository notifications, ICurrentUser currentUser)
    : IQueryHandler<GetNotificationsQuery, IReadOnlyList<NotificationItem>>
{
    private const int Limit = 20;

    public async Task<Result<IReadOnlyList<NotificationItem>>> Handle(
        GetNotificationsQuery query, CancellationToken cancellationToken) =>
        Result.Success(await notifications.GetLatestAsync(currentUser.Id, Limit, cancellationToken));
}
