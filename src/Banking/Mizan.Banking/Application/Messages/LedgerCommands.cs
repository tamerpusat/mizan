using Mizan.Banking.Domain.Statements;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

// What this service asks the ledger to book. The ledger says what it needs for that, in its contract.

/// <param name="TopUpId">What the customer has paid for. The ledger books it once under this id.</param>
/// <param name="WalletId">Where the money belongs.</param>
/// <param name="Amount">How much has arrived at the bank.</param>
/// <param name="Currency">The currency of the wallet.</param>
[MessageName("ledger.commands.deposit-money.v1")]
internal sealed record DepositMoney(Guid TopUpId, Guid WalletId, decimal Amount, string Currency);

/// <param name="Currency">Which of our accounts it is about.</param>
/// <param name="Until">How far it goes. What the bank has booked later is not on it.</param>
/// <param name="LinesInAll">
/// How many lines there are on this account until then, from the first day on. Messages can overtake each other, or get stuck.
/// This is how the ledger knows whether it has got everything.
/// </param>
/// <param name="Lines">Some of them. The same line can be sent again, on a later statement of the same day.</param>
[MessageName("ledger.commands.record-statement.v1")]
internal sealed record RecordStatement(
    string Currency, DateTimeOffset Until, long LinesInAll, IReadOnlyList<StatementLine> Lines)
{
    /// <summary>
    /// The broker refuses messages that are too large, and everything behind them would have to wait. This many lines are less
    /// than a megabyte.
    /// </summary>
    public const int MostLines = 5_000;

    public static IEnumerable<RecordStatement> PartsOf(AccountStatement statement, long linesInAll) =>
        statement.Lines.Chunk(MostLines).DefaultIfEmpty([])
            .Select(lines => new RecordStatement(statement.Currency.Code, statement.Until, linesInAll, lines));
}

/// <param name="TransactionId">Which withdrawal the bank has paid out.</param>
[MessageName("ledger.commands.complete-withdrawal.v1")]
internal sealed record CompleteWithdrawal(Guid TransactionId);

/// <param name="TransactionId">Which withdrawal the bank could not pay out.</param>
/// <param name="Reason">Why, in one word such as "AccountClosed".</param>
[MessageName("ledger.commands.return-withdrawal.v1")]
internal sealed record ReturnWithdrawal(Guid TransactionId, string Reason);
