using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

// What this service hears from the ledger. The ledger says more, but only what is needed here is written down.

/// <param name="TransactionId">Identifies the withdrawal, also at the bank and in what the ledger hears about it.</param>
/// <param name="From">Whose money it is.</param>
/// <param name="Iban">Where it has to go.</param>
[MessageName("ledger.events.withdrawal-requested.v1")]
internal sealed record WithdrawalRequested(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From, string Iban);

internal sealed record WalletInMessage(string OwnerName);
