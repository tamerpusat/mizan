using Mizan.Notifications.Domain;
using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

internal sealed class TransactionReversedHandler(INotificationRepository notifications)
    : IMessageHandler<TransactionReversed>
{
    public async Task HandleAsync(
        TransactionReversed message, MessageContext context, CancellationToken cancellationToken)
    {
        await TellAsync(message.From, NotificationKind.MoneyTakenBack);
        if (message.To is not null)
        {
            await TellAsync(message.To, NotificationKind.MoneyReturned);
        }

        Task TellAsync(Reader reader, NotificationKind kind) => notifications.AddAsync(
            Notification.AboutMoney(reader.OwnerId, kind, message.Amount, message.Currency, context.OccurredAt),
            cancellationToken);
    }
}
