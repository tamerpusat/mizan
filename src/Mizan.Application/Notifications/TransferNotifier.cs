using MediatR;
using Mizan.Application.Abstractions.Messaging;
using Mizan.Domain.Ledger;

namespace Mizan.Application.Notifications;

internal sealed class TransferNotifier(INotificationRepository notifications)
    : INotificationHandler<DomainEventNotification<MoneyTransferred>>
{
    public Task Handle(DomainEventNotification<MoneyTransferred> notification, CancellationToken cancellationToken)
    {
        var transferred = notification.DomainEvent;
        var amount = Money.Of(transferred.Amount, Currency.FromCode(transferred.Currency).Value);

        return notifications.NotifyOwnerAsync(
            transferred.DestinationWalletId,
            new Announcement(
                transferred.EventId,
                NotificationKind.MoneyReceived,
                amount,
                transferred.OccurredAt,
                From: transferred.SourceWalletId),
            cancellationToken);
    }
}
