using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

// What others can ask the ledger to do. Who may do so stands in the settings of the broker. As with the events, others
// depend on the names and on the fields.

/// <param name="WalletId">Which wallet nobody may use any more.</param>
/// <param name="CaseId">Which case of the risk service is the reason.</param>
[MessageName("ledger.commands.freeze-wallet.v1")]
public sealed record FreezeWalletMessage(Guid WalletId, Guid CaseId);

/// <param name="TopUpId">What the customer has paid for. The deposit gets the same id, so it is booked once.</param>
/// <param name="WalletId">Where the money belongs.</param>
/// <param name="Amount">How much has arrived at the bank.</param>
/// <param name="Currency">The currency of the wallet.</param>
[MessageName("ledger.commands.deposit-money.v1")]
public sealed record DepositMoneyMessage(Guid TopUpId, Guid WalletId, decimal Amount, string Currency);

/// <param name="TransactionId">Which withdrawal the bank has paid out.</param>
[MessageName("ledger.commands.complete-withdrawal.v1")]
public sealed record CompleteWithdrawalMessage(Guid TransactionId);

/// <param name="TransactionId">Which withdrawal the bank could not pay out.</param>
/// <param name="Reason">Why, in one word such as "AccountClosed".</param>
[MessageName("ledger.commands.return-withdrawal.v1")]
public sealed record ReturnWithdrawalMessage(Guid TransactionId, string Reason);

/// <param name="WalletId">Which wallet can be used again, unless it is frozen for another reason.</param>
/// <param name="CaseId">Which case of the risk service is no reason any more.</param>
[MessageName("ledger.commands.unfreeze-wallet.v1")]
public sealed record UnfreezeWalletMessage(Guid WalletId, Guid CaseId);
