using Mizan.UseCases.Messaging;

namespace Mizan.Risk.Application.Messages;

// What this service hears from the ledger. The ledger says more, but only what is needed here is written down.

[MessageName("ledger.events.money-transferred.v1")]
internal sealed record MoneyTransferred(
    Guid TransactionId, decimal Amount, string Currency, WalletInMessage From, WalletInMessage To);

internal sealed record WalletInMessage(Guid WalletId, string WalletNumber, string OwnerName);
