using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

// What this service asks the ledger to book. The ledger says what it needs for that, in its contract.

/// <param name="TopUpId">What the customer has paid for. The ledger books it once under this id.</param>
/// <param name="WalletId">Where the money belongs.</param>
/// <param name="Amount">How much has arrived at the bank.</param>
/// <param name="Currency">The currency of the wallet.</param>
[MessageName("ledger.commands.deposit-money.v1")]
internal sealed record DepositMoney(Guid TopUpId, Guid WalletId, decimal Amount, string Currency);

/// <param name="TransactionId">Which withdrawal the bank has paid out.</param>
[MessageName("ledger.commands.complete-withdrawal.v1")]
internal sealed record CompleteWithdrawal(Guid TransactionId);

/// <param name="TransactionId">Which withdrawal the bank could not pay out.</param>
/// <param name="Reason">Why, in one word such as "AccountClosed".</param>
[MessageName("ledger.commands.return-withdrawal.v1")]
internal sealed record ReturnWithdrawal(Guid TransactionId, string Reason);
