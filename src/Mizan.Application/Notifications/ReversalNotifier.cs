using MediatR;
using Mizan.Application.Abstractions.Messaging;
using Mizan.Domain.Ledger;

namespace Mizan.Application.Notifications;

internal sealed class ReversalNotifier(INotificationRepository notifications, ILedgerRepository ledger)
    : INotificationHandler<DomainEventNotification<TransactionReversed>>
{
    public async Task Handle(
        DomainEventNotification<TransactionReversed> notification, CancellationToken cancellationToken)
    {
        var reversed = notification.DomainEvent;
        var reversal = await ledger.GetAsync(reversed.TransactionId, cancellationToken)
            ?? throw new InvalidOperationException($"Reversal {reversed.TransactionId} is not in the ledger.");

        foreach (var entry in reversal.Entries)
        {
            var (kind, amount) = entry.Amount.Amount > 0
                ? (NotificationKind.MoneyReturned, entry.Amount)
                : (NotificationKind.MoneyTakenBack, -entry.Amount);

            await notifications.NotifyOwnerAsync(
                entry.AccountId,
                new Announcement(reversed.EventId, kind, amount, reversed.OccurredAt),
                cancellationToken);
        }
    }
}
