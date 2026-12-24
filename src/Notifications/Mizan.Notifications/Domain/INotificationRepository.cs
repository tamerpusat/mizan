namespace Mizan.Notifications.Domain;

internal interface INotificationRepository
{
    Task AddAsync(Notification notification, CancellationToken cancellationToken);

    /// <returns>The latest one first.</returns>
    Task<IReadOnlyList<Notification>> GetLatestAsync(Guid userId, int limit, CancellationToken cancellationToken);
}
