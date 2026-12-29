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

/// <param name="Currency">Which of our accounts at the bank it is about.</param>
/// <param name="Until">How far the statement goes to which this belongs.</param>
/// <param name="LinesInAll">
/// How many lines there are on this account until then, since the bank has told us for the first time. As long as some of them
/// have not arrived here, nobody can say what is missing at the bank.
/// </param>
/// <param name="Lines">Some of them. They may have been told before.</param>
[MessageName("ledger.commands.record-statement.v1")]
public sealed record RecordStatementMessage(
    string Currency, DateTimeOffset Until, long LinesInAll, IReadOnlyList<StatementLineInMessage> Lines);

/// <param name="Id">The number that the bank has given to it.</param>
/// <param name="Reference">The deposit or the withdrawal that it belongs to. Null if it does not come from us.</param>
/// <param name="Amount">More than zero if we have got the money, and less if we have paid it.</param>
/// <param name="BookedAt">When the bank has booked it.</param>
/// <param name="Text">What else the bank says about it.</param>
public sealed record StatementLineInMessage(
    string Id, decimal Amount, DateTimeOffset BookedAt, Guid? Reference = null, string? Text = null);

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
