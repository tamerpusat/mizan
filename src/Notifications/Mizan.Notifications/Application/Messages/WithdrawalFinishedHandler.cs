using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

/// <summary>Tells customers what the bank has made of their withdrawal. They asked for it a while ago.</summary>
internal sealed class WithdrawalFinishedHandler(INotificationRepository notifications)
    : IMessageHandler<WithdrawalCompleted>, IMessageHandler<WithdrawalReturned>
{
    public Task HandleAsync(WithdrawalCompleted message, MessageContext context, CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutMoney(
                message.From.OwnerId,
                NotificationKind.MoneyPaidOut,
                message.Amount,
                message.Currency,
                context.OccurredAt),
            cancellationToken);

    public Task HandleAsync(WithdrawalReturned message, MessageContext context, CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutMoney(
                message.From.OwnerId,
                NotificationKind.MoneyNotPaidOut,
                message.Amount,
                message.Currency,
                context.OccurredAt,
                reason: message.Reason),
            cancellationToken);
}
