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

/// <param name="From">Who had to give the money back.</param>
/// <param name="To">Who has got it back. Null if it was a deposit: then it has left the system again.</param>
[MessageName("ledger.events.transaction-reversed.v1")]
public sealed record TransactionReversedMessage(
    Guid TransactionId,
    Guid OriginalTransactionId,
    decimal Amount,
    string Currency,
    WalletInMessage From,
    WalletInMessage? To);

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
