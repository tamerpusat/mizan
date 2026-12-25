using Mizan.UseCases;

namespace Mizan.Ledger.Application.Wallets.GetStatement;

/// <param name="Before">The cursor from the previous page, or null for the first page.</param>
public sealed record GetStatementQuery(Guid WalletId, long? Before, int Limit) : IQuery<Statement>;

/// <param name="NextCursor">Pass this as "before" to get the next page. Null on the last page.</param>
public sealed record Statement(IReadOnlyList<StatementLine> Lines, long? NextCursor);

/// <param name="Amount">Negative when money left the wallet.</param>
/// <param name="Counterparty">The other customer, or null when the money comes from the bank or goes there.</param>
/// <param name="FollowUp">What has become of it: "Reversal", "Payout" or "Return". Null if nothing has.</param>
public sealed record StatementLine(
    long EntryId,
    Guid TransactionId,
    string Type,
    decimal Amount,
    decimal BalanceAfter,
    string? Counterparty,
    string? Description,
    string? FollowUp,
    DateTimeOffset PostedAt);
