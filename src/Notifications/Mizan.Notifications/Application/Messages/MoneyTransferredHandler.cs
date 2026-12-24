using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

/// <summary>Tells the recipient. The sender knows, because it was them.</summary>
internal sealed class MoneyTransferredHandler(INotificationRepository notifications) : IMessageHandler<MoneyTransferred>
{
    public Task HandleAsync(MoneyTransferred message, MessageContext context, CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutMoney(
                message.To.OwnerId,
                NotificationKind.MoneyReceived,
                message.Amount,
                message.Currency,
                context.OccurredAt,
                message.From.OwnerName),
            cancellationToken);
}
