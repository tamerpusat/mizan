using Mizan.UseCases.Messaging;

namespace Mizan.Risk.Application.Messages;

// What this service hears from the ledger. The ledger says more, but only what is needed here is written down.

[MessageName("ledger.events.money-transferred.v1")]
internal sealed record MoneyTransferred(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From, WalletInMessage To);

/// <summary>
/// Somebody wants to have money in their account at a bank. It counts as gone, also if the bank sends it back later: what
/// is suspicious is that somebody tries.
/// </summary>
[MessageName("ledger.events.withdrawal-requested.v1")]
internal sealed record WithdrawalRequested(Guid TransactionId, decimal Amount, string Currency, WalletInMessage From);

internal sealed record WalletInMessage(Guid WalletId, string WalletNumber, string OwnerName);
