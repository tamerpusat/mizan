using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

internal sealed class MoneyDepositedHandler(INotificationRepository notifications) : IMessageHandler<MoneyDeposited>
{
    public Task HandleAsync(MoneyDeposited message, MessageContext context, CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutMoney(
                message.To.OwnerId, NotificationKind.MoneyAdded, message.Amount, message.Currency, context.OccurredAt),
            cancellationToken);
}
