using Mizan.UseCases.Messaging;

namespace Mizan.Notifications.Application.Messages;

// What this service hears from the ledger. The ledger says more, but only what is needed here is written down. So it
// can change everything else without anybody here noticing.

[MessageName("ledger.events.money-deposited.v1")]
internal sealed record MoneyDeposited(decimal Amount, string Currency, Reader To);

/// <param name="Amount">How much was taken out of the wallet again.</param>
/// <param name="Currency">The currency of the wallet.</param>
/// <param name="From">Who has lost it, because the bank does not have the money.</param>
[MessageName("ledger.events.deposit-taken-back.v1")]
internal sealed record DepositTakenBack(decimal Amount, string Currency, Reader From);

[MessageName("ledger.events.money-transferred.v1")]
internal sealed record MoneyTransferred(decimal Amount, string Currency, Counterparty From, Reader To);

/// <param name="Amount">How much money went back.</param>
/// <param name="Currency">The currency of both wallets.</param>
/// <param name="From">Who had to give it back.</param>
/// <param name="To">Who has got it back.</param>
[MessageName("ledger.events.transaction-reversed.v1")]
internal sealed record TransactionReversed(decimal Amount, string Currency, Reader From, Reader To);

[MessageName("ledger.events.withdrawal-completed.v1")]
internal sealed record WithdrawalCompleted(decimal Amount, string Currency, Reader From);

/// <param name="Amount">How much money is back in the wallet.</param>
/// <param name="Currency">The currency of the wallet.</param>
/// <param name="From">Who wanted to have it paid out.</param>
/// <param name="Reason">Why the bank could not do that, in one word such as "AccountClosed".</param>
[MessageName("ledger.events.withdrawal-returned.v1")]
internal sealed record WithdrawalReturned(decimal Amount, string Currency, Reader From, string Reason);

[MessageName("ledger.events.wallet-frozen.v1")]
internal sealed record WalletFrozen(Reader Wallet, string Currency);

[MessageName("ledger.events.wallet-unfrozen.v1")]
internal sealed record WalletUnfrozen(Reader Wallet, string Currency);

/// <summary>The owner of a wallet who is told what has happened.</summary>
internal sealed record Reader(Guid OwnerId);

/// <summary>The owner of a wallet whose name is mentioned.</summary>
internal sealed record Counterparty(string OwnerName);
