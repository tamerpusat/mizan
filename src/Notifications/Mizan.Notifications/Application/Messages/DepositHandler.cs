using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

internal sealed class DepositHandler(INotificationRepository notifications)
    : IMessageHandler<MoneyDeposited>, IMessageHandler<DepositTakenBack>
{
    public Task HandleAsync(MoneyDeposited message, MessageContext context, CancellationToken cancellationToken) =>
        TellAsync(
            message.To, NotificationKind.MoneyAdded, message.Amount, message.Currency, context, cancellationToken);

    public Task HandleAsync(DepositTakenBack message, MessageContext context, CancellationToken cancellationToken) =>
        TellAsync(
            message.From, NotificationKind.DepositTakenBack, message.Amount, message.Currency, context, cancellationToken);

    private Task TellAsync(
        Reader reader,
        NotificationKind kind,
        decimal amount,
        string currency,
        MessageContext context,
        CancellationToken cancellationToken) =>
        notifications.AddAsync(
            Notification.AboutMoney(reader.OwnerId, kind, amount, currency, context.OccurredAt), cancellationToken);
}
