using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

// What this service hears from the ledger. The ledger says more, but only what is needed here is written down.

/// <param name="TransactionId">Identifies the withdrawal, also at the bank and in what the ledger hears about it.</param>
/// <param name="From">Whose money it is.</param>
/// <param name="Iban">Where it has to go.</param>
[MessageName("ledger.events.withdrawal-requested.v1")]
internal sealed record WithdrawalRequested(
    Guid TransactionId, decimal Amount, string Currency, Payee From, string Iban);

/// <summary>The account at the bank has to be in this name.</summary>
internal sealed record Payee(string OwnerName);

[MessageName("ledger.events.wallet-opened.v1")]
internal sealed record WalletOpened(WalletInMessage Wallet, string Currency);

[MessageName("ledger.events.wallet-frozen.v1")]
internal sealed record WalletFrozen(WalletInMessage Wallet, string Currency);

[MessageName("ledger.events.wallet-unfrozen.v1")]
internal sealed record WalletUnfrozen(WalletInMessage Wallet, string Currency);

internal sealed record WalletInMessage(Guid WalletId, Guid OwnerId);
