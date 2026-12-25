using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Domain.TopUps;
using Mizan.SharedKernel;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

/// <summary>Turns what the bank has done into what the ledger has to book.</summary>
internal sealed class CommandPublisher(IMessageSender messages)
{
    /// <summary>Belongs to saving the object: the messages are sent if the transaction is committed.</summary>
    public void Publish(AggregateRoot changed)
    {
        foreach (var domainEvent in changed.DequeueDomainEvents())
        {
            messages.Send(Translate(domainEvent), new MessageContext(domainEvent.EventId, domainEvent.OccurredAt));
        }
    }

    private static object Translate(IDomainEvent domainEvent) => domainEvent switch
    {
        TopUpPaid paid => new DepositMoney(paid.TopUpId, paid.WalletId, paid.Amount.Amount, paid.Amount.Currency.Code),
        PayoutCompleted completed => new CompleteWithdrawal(completed.PayoutId),
        PayoutRejected rejected => new ReturnWithdrawal(rejected.PayoutId, rejected.Reason.ToString()),
        _ => throw new NotSupportedException($"There is no message that tells others about {domainEvent.GetType().Name}."),
    };
}
