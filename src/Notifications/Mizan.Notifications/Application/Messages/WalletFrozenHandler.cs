using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

internal sealed class WalletFrozenHandler(INotificationRepository notifications) : IMessageHandler<WalletFrozen>
{
    public Task HandleAsync(WalletFrozen message, MessageContext context, CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutWallet(
                message.Wallet.OwnerId, NotificationKind.WalletFrozen, message.Currency, context.OccurredAt),
            cancellationToken);
}
