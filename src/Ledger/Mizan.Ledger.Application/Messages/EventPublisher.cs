using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases.Messaging;
using static Mizan.Ledger.Application.Messages.WalletInMessage;

namespace Mizan.Ledger.Application.Messages;

/// <summary>
/// Tells the other services what has happened. They get messages and not the events themselves, so that the domain can
/// be changed without asking anybody.
/// </summary>
public sealed class EventPublisher(IMessageSender messages)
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
        MoneyDeposited deposited => new MoneyDepositedMessage(
            deposited.TransactionId, deposited.Amount.Amount, deposited.Amount.Currency.Code, From(deposited.To)),

        DepositTakenBack taken => new DepositTakenBackMessage(
            taken.TransactionId, taken.Amount.Amount, taken.Amount.Currency.Code, From(taken.From)),

        MoneyTransferred transferred => new MoneyTransferredMessage(
            transferred.TransactionId,
            transferred.Amount.Amount,
            transferred.Amount.Currency.Code,
            From(transferred.From),
            From(transferred.To)),

        TransactionReversed reversed => new TransactionReversedMessage(
            reversed.TransactionId,
            reversed.OriginalTransactionId,
            reversed.Amount.Amount,
            reversed.Amount.Currency.Code,
            From(reversed.From),
            From(reversed.To)),

        WithdrawalRequested requested => new WithdrawalRequestedMessage(
            requested.TransactionId,
            requested.Amount.Amount,
            requested.Amount.Currency.Code,
            From(requested.From),
            requested.Iban.Value),

        WithdrawalCompleted completed => new WithdrawalCompletedMessage(
            completed.TransactionId, completed.Amount.Amount, completed.Amount.Currency.Code, From(completed.From)),

        WithdrawalReturned returned => new WithdrawalReturnedMessage(
            returned.TransactionId,
            returned.Amount.Amount,
            returned.Amount.Currency.Code,
            From(returned.From),
            returned.Reason),

        WalletOpened opened => new WalletOpenedMessage(From(opened.Wallet), opened.Currency.Code),

        WalletFrozen frozen => new WalletFrozenMessage(From(frozen.Wallet), frozen.Currency.Code),

        WalletUnfrozen unfrozen => new WalletUnfrozenMessage(From(unfrozen.Wallet), unfrozen.Currency.Code),

        _ => throw new NotSupportedException($"There is no message that tells others about {domainEvent.GetType().Name}."),
    };
}
