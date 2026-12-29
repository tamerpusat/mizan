using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

// What the ledger tells everybody who wants to know. Others depend on the names and on the fields, so a field may be
// added at any time. One that is renamed, removed or gets another meaning needs a new version of the message.

[MessageName("ledger.events.money-deposited.v1")]
public sealed record MoneyDepositedMessage(Guid TransactionId, decimal Amount, string Currency, WalletInMessage To);

[MessageName("ledger.events.money-transferred.v1")]
public sealed record MoneyTransferredMessage(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From, WalletInMessage To);

/// <param name="From">Out of which wallet the money was taken again, because the bank does not have it.</param>
[MessageName("ledger.events.deposit-taken-back.v1")]
public sealed record DepositTakenBackMessage(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From);

/// <param name="From">Who had to give the money back.</param>
/// <param name="To">Who has got it back.</param>
[MessageName("ledger.events.transaction-reversed.v1")]
public sealed record TransactionReversedMessage(
    Guid TransactionId,
    Guid OriginalTransactionId,
    decimal Amount,
    string Currency,
    WalletInMessage From,
    WalletInMessage To);

/// <param name="TransactionId">Identifies the withdrawal, also in what follows.</param>
/// <param name="From">The wallet that the money has left. The account at the bank has to belong to the same person.</param>
/// <param name="Iban">Where the money has to go. The ledger itself only keeps enough of it to recognise it.</param>
[MessageName("ledger.events.withdrawal-requested.v1")]
public sealed record WithdrawalRequestedMessage(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From, string Iban);

[MessageName("ledger.events.withdrawal-completed.v1")]
public sealed record WithdrawalCompletedMessage(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From);

/// <param name="From">The wallet that the money has left, and is back in.</param>
/// <param name="Reason">Why the bank could not pay it out, in one word such as "AccountClosed".</param>
[MessageName("ledger.events.withdrawal-returned.v1")]
public sealed record WithdrawalReturnedMessage(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From, string Reason);

[MessageName("ledger.events.wallet-opened.v1")]
public sealed record WalletOpenedMessage(WalletInMessage Wallet, string Currency);

[MessageName("ledger.events.wallet-frozen.v1")]
public sealed record WalletFrozenMessage(WalletInMessage Wallet, string Currency);

[MessageName("ledger.events.wallet-unfrozen.v1")]
public sealed record WalletUnfrozenMessage(WalletInMessage Wallet, string Currency);

/// <summary>Everything about a wallet that others would otherwise have to come back and ask for.</summary>
public sealed record WalletInMessage(Guid WalletId, string WalletNumber, Guid OwnerId, string OwnerName)
{
    public static WalletInMessage From(WalletIdentity wallet) =>
        new(wallet.Id, wallet.Number.Value, wallet.Owner.Id, wallet.Owner.Name);
}
