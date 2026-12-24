using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

internal sealed class WalletUnfrozenHandler(INotificationRepository notifications) : IMessageHandler<WalletUnfrozen>
{
    public Task HandleAsync(WalletUnfrozen message, MessageContext context, CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutWallet(
                message.Wallet.OwnerId, NotificationKind.WalletUnfrozen, message.Currency, context.OccurredAt),
            cancellationToken);
}
