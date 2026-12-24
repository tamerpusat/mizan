using MediatR;
using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Wallets;
using Mizan.Domain.Ledger;

namespace Mizan.Application.Notifications;

internal sealed class TransferNotifier(INotificationRepository notifications, IWalletQueries wallets)
    : INotificationHandler<DomainEventNotification<MoneyTransferred>>
{
    public async Task Handle(
        DomainEventNotification<MoneyTransferred> notification, CancellationToken cancellationToken)
    {
        var transferred = notification.DomainEvent;
        var amount = Money.Of(transferred.Amount, Currency.FromCode(transferred.Currency).Value);
        var sender = await wallets.GetOwnerNameAsync(transferred.SourceWalletId, cancellationToken);

        await notifications.NotifyOwnerAsync(
            transferred.DestinationWalletId,
            new Announcement(
                transferred.EventId, NotificationKind.MoneyReceived, amount, transferred.OccurredAt, sender),
            cancellationToken);
    }
}
