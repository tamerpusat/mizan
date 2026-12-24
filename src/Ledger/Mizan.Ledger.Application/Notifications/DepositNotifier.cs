using MediatR;
using Mizan.Ledger.Application.Abstractions.Messaging;
using Mizan.Ledger.Domain.Transactions;

namespace Mizan.Ledger.Application.Notifications;

internal sealed class DepositNotifier(INotificationRepository notifications)
    : INotificationHandler<DomainEventNotification<MoneyDeposited>>
{
    public Task Handle(DomainEventNotification<MoneyDeposited> notification, CancellationToken cancellationToken)
    {
        var deposited = notification.DomainEvent;
        var amount = Money.Of(deposited.Amount, Currency.FromCode(deposited.Currency).Value);

        return notifications.NotifyOwnerAsync(
            deposited.WalletId,
            new Announcement(deposited.EventId, NotificationKind.MoneyAdded, amount, deposited.OccurredAt),
            cancellationToken);
    }
}
