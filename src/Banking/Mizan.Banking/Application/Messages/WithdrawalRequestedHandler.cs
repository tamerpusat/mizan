using Mizan.Banking.Domain.Payouts;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

/// <summary>Only writes the order down. The bank is asked later, by somebody who has the patience for it.</summary>
internal sealed class WithdrawalRequestedHandler(IPayoutRepository payouts) : IMessageHandler<WithdrawalRequested>
{
    public Task HandleAsync(WithdrawalRequested message, MessageContext context, CancellationToken cancellationToken) =>
        payouts.AddAsync(
            Payout.Request(
                new TransferOrder(
                    message.TransactionId, message.Amount, message.Currency, message.Iban, message.From.OwnerName),
                context.OccurredAt),
            cancellationToken);
}
